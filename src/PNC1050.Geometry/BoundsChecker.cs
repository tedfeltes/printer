namespace PNC1050.Geometry;

using PNC1050.Core;

public enum OutOfBoundsAction
{
    ScaleToFit,
    Continue,
    Cancel
}

public sealed class BoundsCheckResult
{
    public bool IsWithinBounds { get; init; }
    public BoundingBox GeometryBounds { get; init; }
    public BoundingBox PrintableArea { get; init; }
    public double DrawingExtentMm { get; init; }
    public double AvailableExtentMm { get; init; }
    public string? WarningMessage { get; init; }
}

public static class BoundsChecker
{
    public static BoundsCheckResult Check(VectorDocument document, BoundingBox printableArea)
    {
        var bounds = document.GetBoundingBox();
        var drawingW = bounds.Width;
        var drawingH = bounds.Height;
        var availableW = printableArea.Width;
        var availableH = printableArea.Height;

        var exceeds =
            bounds.MinX < printableArea.MinX ||
            bounds.MinY < printableArea.MinY ||
            bounds.MaxX > printableArea.MaxX ||
            bounds.MaxY > printableArea.MaxY;

        var drawingExtent = Math.Max(drawingW, drawingH);
        var availableExtent = Math.Max(availableW, availableH);

        return new BoundsCheckResult
        {
            IsWithinBounds = !exceeds,
            GeometryBounds = bounds,
            PrintableArea = printableArea,
            DrawingExtentMm = drawingExtent,
            AvailableExtentMm = availableExtent,
            WarningMessage = exceeds
                ? $"PLOT EXTENT EXCEEDS PNC-1050 PRINTABLE AREA.{Environment.NewLine}" +
                  $"Drawing: {drawingExtent:F1} mm{Environment.NewLine}" +
                  $"Available: {availableExtent:F1} mm"
                : null
        };
    }
}
