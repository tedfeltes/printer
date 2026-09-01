namespace PNC1050.AutodeskPlot;

using System.Globalization;
using System.Text;
using PNC1050.Core;
using PNC1050.Geometry;
using PNC1050.Paper;

/// <summary>
/// Writes a simple vector PDF (PDF 1.4 path strokes) from plotting geometry.
/// Used to archive Civil 3D spool jobs under spool/PDF/.
/// </summary>
public static class PlotPdfWriter
{
    private const double PtPerMm = 72.0 / 25.4;

    public static void Write(VectorDocument document, PaperSize paper, string pdfPath)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(paper);
        if (string.IsNullOrWhiteSpace(pdfPath))
            throw new PlotException(PlotErrorCode.ConfigurationError, "PDF path is empty.");

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(pdfPath))!);

        var pageWpt = paper.MachineLengthMm * PtPerMm;
        var pageHpt = paper.MachineWidthMm * PtPerMm;
        var content = BuildContentStream(document, paper, pageHpt);

        var objects = new List<byte[]>();
        // 1: Catalog
        objects.Add(Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"));
        // 2: Pages
        objects.Add(Encoding.ASCII.GetBytes("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"));
        // 3: Page
        objects.Add(Encoding.ASCII.GetBytes(
            $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {F(pageWpt)} {F(pageHpt)}] /Contents 4 0 R /Resources << /ProcSet [/PDF] >> >>"));
        // 4: Content stream
        var contentBytes = Encoding.ASCII.GetBytes(content);
        var streamObj = Encoding.ASCII.GetBytes($"<< /Length {contentBytes.Length} >>\nstream\n")
            .Concat(contentBytes)
            .Concat(Encoding.ASCII.GetBytes("\nendstream"))
            .ToArray();
        objects.Add(streamObj);

        using var fs = File.Create(pdfPath);
        WritePdf(fs, objects);
    }

    public static string GetArchivePath(string sourcePlotPath)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(sourcePlotPath))
                  ?? throw new PlotException(PlotErrorCode.ConfigurationError, "Cannot resolve plot directory.");
        var pdfDir = Path.Combine(dir, "PDF");
        var name = Path.GetFileNameWithoutExtension(sourcePlotPath) + ".pdf";
        return Path.Combine(pdfDir, name);
    }

    private static string BuildContentStream(VectorDocument document, PaperSize paper, double pageHpt)
    {
        var sb = new StringBuilder();
        sb.AppendLine("q");
        sb.AppendLine("0.2 w");
        sb.AppendLine("1 J"); // round caps
        sb.AppendLine("1 j"); // round joins

        foreach (var entity in document.Entities)
        {
            var (r, g, b) = PenRgb(entity.PenNumber);
            sb.Append(F(r)).Append(' ').Append(F(g)).Append(' ').Append(F(b)).AppendLine(" RG");

            switch (entity)
            {
                case LineEntity line:
                    AppendLine(sb, line.Start, line.End, pageHpt, paper.MachineWidthMm);
                    break;
                case PolylineEntity poly:
                    if (poly.Vertices.Count < 2) break;
                    for (var i = 1; i < poly.Vertices.Count; i++)
                        AppendLine(sb, poly.Vertices[i - 1], poly.Vertices[i], pageHpt, paper.MachineWidthMm);
                    if (poly.Closed && poly.Vertices.Count > 2)
                        AppendLine(sb, poly.Vertices[^1], poly.Vertices[0], pageHpt, paper.MachineWidthMm);
                    break;
                case CircleEntity circle:
                    AppendCircle(sb, circle.Center, circle.RadiusMm, pageHpt, paper.MachineWidthMm);
                    break;
                case VectorTextEntity text:
                    foreach (var stroke in text.Strokes)
                    {
                        if (stroke.Vertices.Count < 2) continue;
                        for (var i = 1; i < stroke.Vertices.Count; i++)
                            AppendLine(sb, stroke.Vertices[i - 1], stroke.Vertices[i], pageHpt, paper.MachineWidthMm);
                    }
                    break;
                case HatchEntity hatch:
                    foreach (var line in hatch.Lines)
                        AppendLine(sb, line.Start, line.End, pageHpt, paper.MachineWidthMm);
                    break;
                case ArcEntity arc:
                {
                    var approx = new CurveApproximator().ApproximateArc(arc);
                    for (var i = 1; i < approx.Vertices.Count; i++)
                        AppendLine(sb, approx.Vertices[i - 1], approx.Vertices[i], pageHpt, paper.MachineWidthMm);
                    break;
                }
                case EllipseEntity ellipse:
                {
                    var approx = new CurveApproximator().ApproximateEllipse(ellipse);
                    for (var i = 1; i < approx.Vertices.Count; i++)
                        AppendLine(sb, approx.Vertices[i - 1], approx.Vertices[i], pageHpt, paper.MachineWidthMm);
                    break;
                }
            }
        }

        sb.AppendLine("Q");
        return sb.ToString();
    }

    private static void AppendLine(StringBuilder sb, Point2D a, Point2D b, double pageHpt, double pageHmm)
    {
        // Machine: X=feed along page length, Y=carriage; PDF origin bottom-left, Y up.
        var ax = a.X * PtPerMm;
        var ay = pageHpt - (a.Y * PtPerMm);
        var bx = b.X * PtPerMm;
        var by = pageHpt - (b.Y * PtPerMm);
        _ = pageHmm;
        sb.Append(F(ax)).Append(' ').Append(F(ay)).AppendLine(" m");
        sb.Append(F(bx)).Append(' ').Append(F(by)).AppendLine(" l");
        sb.AppendLine("S");
    }

    private static void AppendCircle(StringBuilder sb, Point2D c, double rMm, double pageHpt, double pageHmm)
    {
        // Four cubic Bézier arcs approximating a circle (kappa = 4*(√2-1)/3).
        const double k = 0.5522847498;
        var cx = c.X * PtPerMm;
        var cy = pageHpt - (c.Y * PtPerMm);
        var r = rMm * PtPerMm;
        var ok = r * k;
        _ = pageHmm;
        sb.Append(F(cx + r)).Append(' ').Append(F(cy)).AppendLine(" m");
        sb.Append(F(cx + r)).Append(' ').Append(F(cy + ok)).Append(' ')
          .Append(F(cx + ok)).Append(' ').Append(F(cy + r)).Append(' ')
          .Append(F(cx)).Append(' ').Append(F(cy + r)).AppendLine(" c");
        sb.Append(F(cx - ok)).Append(' ').Append(F(cy + r)).Append(' ')
          .Append(F(cx - r)).Append(' ').Append(F(cy + ok)).Append(' ')
          .Append(F(cx - r)).Append(' ').Append(F(cy)).AppendLine(" c");
        sb.Append(F(cx - r)).Append(' ').Append(F(cy - ok)).Append(' ')
          .Append(F(cx - ok)).Append(' ').Append(F(cy - r)).Append(' ')
          .Append(F(cx)).Append(' ').Append(F(cy - r)).AppendLine(" c");
        sb.Append(F(cx + ok)).Append(' ').Append(F(cy - r)).Append(' ')
          .Append(F(cx + r)).Append(' ').Append(F(cy - ok)).Append(' ')
          .Append(F(cx + r)).Append(' ').Append(F(cy)).AppendLine(" c");
        sb.AppendLine("S");
    }

    private static (double r, double g, double b) PenRgb(int pen) => pen switch
    {
        1 => (0.05, 0.05, 0.05),
        2 => (0.2, 0.2, 0.2),
        3 => (0.35, 0.35, 0.35),
        7 => (0.7, 0.05, 0.05),
        8 => (0.05, 0.25, 0.7),
        _ => (0.1, 0.1, 0.1)
    };

    private static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    private static void WritePdf(Stream fs, List<byte[]> objects)
    {
        var offsets = new List<long> { 0 }; // object 0 free
        void WriteAscii(string s)
        {
            var b = Encoding.ASCII.GetBytes(s);
            fs.Write(b, 0, b.Length);
        }

        WriteAscii("%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(fs.Position);
            WriteAscii($"{i + 1} 0 obj\n");
            fs.Write(objects[i], 0, objects[i].Length);
            WriteAscii("\nendobj\n");
        }

        var xref = fs.Position;
        WriteAscii($"xref\n0 {objects.Count + 1}\n");
        WriteAscii("0000000000 65535 f \n");
        for (var i = 1; i < offsets.Count; i++)
            WriteAscii($"{offsets[i]:D10} 00000 n \n");
        WriteAscii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\n");
        WriteAscii($"startxref\n{xref}\n%%EOF\n");
    }
}
