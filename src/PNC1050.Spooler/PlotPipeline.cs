namespace PNC1050.Spooler;

using System.Text;
using PNC1050.AutodeskPlot;
using PNC1050.CammGl3;
using PNC1050.Configuration;
using PNC1050.Core;
using PNC1050.Diagnostics;
using PNC1050.Geometry;
using PNC1050.Logging;
using PNC1050.MachineAbstraction;
using PNC1050.Paper;
using PNC1050.Pens;
using PNC1050.PlotQueue;
using PNC1050.Serial;
using PNC1050.Transform;

/// <summary>
/// End-to-end vector plotting pipeline:
/// Autodesk HP-GL → Geometry → Transform/Calibration → Pen sort → CAMM-GL III → Serial.
/// </summary>
public sealed class PlotPipeline
{
    private readonly PlotLogger _logger;
    private readonly PlotQueueService _queue;
    private readonly DiagnosticsService _diagnostics;

    public PlotPipeline(PlotLogger logger, PlotQueueService queue, DiagnosticsService diagnostics)
    {
        _logger = logger;
        _queue = queue;
        _diagnostics = diagnostics;
    }

    public async Task<PlotResult> ProcessAsync(
        DeviceProfile device,
        string plotFilePath,
        string paperName,
        PaperOrientation orientation,
        bool centerPlot = true,
        bool dryRun = false,
        OutOfBoundsAction outOfBoundsAction = OutOfBoundsAction.Cancel,
        CancellationToken cancellationToken = default)
    {
        var job = _queue.Enqueue(new PlotJob
        {
            FileName = Path.GetFileName(plotFilePath),
            PaperSize = paperName,
            SourcePlotPath = plotFilePath,
            DeviceProfileId = device.Id
        });

        try
        {
            _queue.UpdateStatus(job.Id, PlotJobStatus.Preparing);
            _logger.Info($"Preparing plot: {plotFilePath}");

            var pens = new PenManager(device.Pens);
            var ext = Path.GetExtension(plotFilePath).ToLowerInvariant();
            VectorDocument document = ext switch
            {
                ".pdf" => new PdfVectorParser(pens).ParseFile(plotFilePath),
                _ => new HpglParser(pens).ParseFile(plotFilePath)
            };
            job.VectorCount = document.EstimateVectorCount();

            var paperDto = device.PaperSizes.FirstOrDefault(p =>
                               string.Equals(p.Name, paperName, StringComparison.OrdinalIgnoreCase))
                           ?? PaperSizeDto.From(PaperCatalog.GetByName(paperName));
            var paper = paperDto.ToPaperSize().WithOrientation(orientation);
            paper.ValidateAgainstDevice();

            _queue.UpdateStatus(job.Id, PlotJobStatus.Converting);

            var transform = new CoordinateTransform
            {
                RotationDegrees = paper.RequiredCadRotationDegrees,
                CalibrationScaleX = device.Calibration.ScaleX,
                CalibrationScaleY = device.Calibration.ScaleY,
                CalibrationOffsetX = device.Calibration.OffsetX,
                CalibrationOffsetY = device.Calibration.OffsetY
            };

            var layout = new PaperLayoutCalculator();
            var bounds = document.GetBoundingBox();
            if (centerPlot)
            {
                var offset = layout.ComputeCenteringOffset(bounds, paper);
                transform.OffsetX = offset.X;
                transform.OffsetY = offset.Y;
            }

            var transformed = DocumentTransformer.Transform(document, transform);
            var boundsCheck = BoundsChecker.Check(transformed, paper.PrintableArea);
            if (!boundsCheck.IsWithinBounds)
            {
                _logger.Warning(boundsCheck.WarningMessage ?? "Out of bounds");
                switch (outOfBoundsAction)
                {
                    case OutOfBoundsAction.Cancel:
                        throw UserFacingErrors.OutOfBounds(
                            boundsCheck.DrawingExtentMm,
                            boundsCheck.AvailableExtentMm);

                    case OutOfBoundsAction.ScaleToFit:
                    {
                        var scale = layout.ComputeUniformScaleToFit(document.GetBoundingBox(), paper);
                        transform.ScaleX *= scale;
                        transform.ScaleY *= scale;
                        if (centerPlot)
                        {
                            var preCenter = DocumentTransformer.Transform(document, new CoordinateTransform
                            {
                                ScaleX = transform.ScaleX,
                                ScaleY = transform.ScaleY,
                                CalibrationScaleX = transform.CalibrationScaleX,
                                CalibrationScaleY = transform.CalibrationScaleY,
                                CalibrationOffsetX = transform.CalibrationOffsetX,
                                CalibrationOffsetY = transform.CalibrationOffsetY
                            });
                            var off = layout.ComputeCenteringOffset(preCenter.GetBoundingBox(), paper);
                            transform.OffsetX = off.X;
                            transform.OffsetY = off.Y;
                        }

                        transformed = DocumentTransformer.Transform(document, transform);
                        break;
                    }

                    case OutOfBoundsAction.Continue:
                        break;
                }
            }

            // Pen sort before CAMM encoding: all pen-1 vectors, then pen-2, …
            var penSorted = PenSorter.Sort(transformed, device.PenSortMode);
            if (device.PenSortMode != PenSortMode.None)
            {
                var summary = PenSorter.Summarize(penSorted);
                _logger.Info($"Pen sort mode: {device.PenSortMode}");
                foreach (var g in summary)
                    _logger.Info($"  Pen {g.PenNumber}: {g.EntityCount} entities, {g.TotalLengthMm:F1} mm path");
            }

            var converter = new GeometryToMachine { CurveToleranceMm = device.CurveToleranceMm };
            var bodyCommands = converter.Convert(penSorted)
                .Where(c => c is not InitializeCommand and not TerminateCommand)
                .ToList();

            var encoder = new CammGl3Encoder(device.Id, device.DisplayName);
            encoder.Initialize();
            encoder.SetVelocity(device.DefaultToolSpeedCmPerSec);
            encoder.Encode(bodyCommands);
            encoder.Terminate();

            var camm = encoder.GetEncodedStream();
            job.EstimatedPlotBytes = Encoding.ASCII.GetByteCount(camm);
            _logger.Info($"Converted to CAMM-GL III: {job.EstimatedPlotBytes} bytes, {job.VectorCount} vectors");

            var previewSvg = PlotPreviewBuilder.BuildSvg(penSorted, paper);
            var previewPath = Path.ChangeExtension(plotFilePath, ".preview.svg");
            // Keep SVG previews next to source; avoid writing into PDF/ archive folder.
            if (string.Equals(Path.GetFileName(Path.GetDirectoryName(plotFilePath)), "PDF", StringComparison.OrdinalIgnoreCase))
                previewPath = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(plotFilePath))!,
                    Path.GetFileNameWithoutExtension(plotFilePath) + ".preview.svg");
            await File.WriteAllTextAsync(previewPath, previewSvg, cancellationToken).ConfigureAwait(false);

            string? archivePdfPath = null;
            if (ext is not ".pdf")
            {
                archivePdfPath = PlotPdfWriter.GetArchivePath(plotFilePath);
                PlotPdfWriter.Write(penSorted, paper, archivePdfPath);
                _logger.Info($"Archived vector PDF: {archivePdfPath}");
            }

            device.Serial.ChunkSizeBytes = device.TransmissionChunkBytes;
            device.Serial.WriteTimeoutMs = device.TransmissionTimeoutMs;
            device.Serial.ReadTimeoutMs = device.TransmissionTimeoutMs;

            ISerialTransport transport = dryRun
                ? new NullSerialTransport(device.Serial, _logger)
                : new SerialTransport(device.Serial, _logger);

            var progress = new Progress<TransmissionProgress>(p => _diagnostics.ObserveProgress(p));

            _queue.UpdateStatus(job.Id, PlotJobStatus.Transmitting);
            await transport.OpenAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                _logger.Info("PNC-1050 initialization / plot started");
                await transport.WriteControlledAsync(camm, progress, cancellationToken).ConfigureAwait(false);
                _logger.Info($"{transport.BytesTransmitted} bytes transmitted");
                _logger.Info("Plot completed");
            }
            finally
            {
                await transport.CloseAsync().ConfigureAwait(false);
                await transport.DisposeAsync().ConfigureAwait(false);
            }

            _queue.UpdateStatus(job.Id, PlotJobStatus.Completed);
            return new PlotResult
            {
                Job = job,
                CammGl3 = camm,
                PreviewSvgPath = previewPath,
                ArchivePdfPath = archivePdfPath,
                Success = true
            };
        }
        catch (PlotException ex)
        {
            _queue.UpdateStatus(job.Id, PlotJobStatus.Error, ex.ToUserMessage());
            _logger.Error(ex.ToUserMessage());
            return new PlotResult { Job = job, Success = false, Error = ex.ToUserMessage() };
        }
        catch (Exception ex)
        {
            _queue.UpdateStatus(job.Id, PlotJobStatus.Error, ex.Message);
            _logger.Error(ex.Message);
            return new PlotResult { Job = job, Success = false, Error = ex.Message };
        }
    }
}

public sealed class PlotResult
{
    public PlotJob Job { get; init; } = new();
    public string? CammGl3 { get; init; }
    public string? PreviewSvgPath { get; init; }
    /// <summary>Vector PDF written under spool/PDF/ when the source was HP-GL/PLT.</summary>
    public string? ArchivePdfPath { get; init; }
    public bool Success { get; init; }
    public string? Error { get; init; }
}
