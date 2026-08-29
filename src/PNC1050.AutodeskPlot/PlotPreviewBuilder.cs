namespace PNC1050.AutodeskPlot;

using System.Text;
using PNC1050.Core;
using PNC1050.Geometry;
using PNC1050.Paper;

/// <summary>
/// Builds a text/SVG preview of transformed plotting geometry (not the original DWG).
/// </summary>
public static class PlotPreviewBuilder
{
    public static string BuildSvg(VectorDocument document, PaperSize paper, int widthPx = 800)
    {
        var bounds = document.GetBoundingBox();
        var pageW = paper.MachineLengthMm;
        var pageH = paper.MachineWidthMm;
        var heightPx = (int)Math.Ceiling(pageH * (widthPx / Math.Max(pageW, 1)));

        var sb = new StringBuilder();
        sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"")
          .Append(widthPx)
          .Append("\" height=\"")
          .Append(heightPx)
          .Append("\" viewBox=\"0 0 ")
          .Append(pageW.ToString("F3"))
          .Append(' ')
          .Append(pageH.ToString("F3"))
          .AppendLine("\">");
        sb.Append("  <rect x=\"0\" y=\"0\" width=\"")
          .Append(pageW.ToString("F3"))
          .Append("\" height=\"")
          .Append(pageH.ToString("F3"))
          .AppendLine("\" fill=\"#f7f4ef\" stroke=\"#222\" stroke-width=\"0.3\"/>");

        var p = paper.PrintableArea;
        sb.Append("  <rect x=\"")
          .Append(p.MinX.ToString("F3"))
          .Append("\" y=\"")
          .Append((pageH - p.MaxY).ToString("F3"))
          .Append("\" width=\"")
          .Append(p.Width.ToString("F3"))
          .Append("\" height=\"")
          .Append(p.Height.ToString("F3"))
          .AppendLine("\" fill=\"none\" stroke=\"#2a6\" stroke-width=\"0.2\" stroke-dasharray=\"2 1\"/>");
        sb.AppendLine("  <circle cx=\"0\" cy=\"" + pageH.ToString("F3") + "\" r=\"1\" fill=\"#c00\"/>");

        foreach (var entity in document.Entities)
        {
            var color = PenColor(entity.PenNumber);
            switch (entity)
            {
                case LineEntity line:
                    sb.AppendLine(LineSvg(line.Start, line.End, pageH, color));
                    break;
                case PolylineEntity poly:
                    if (poly.Vertices.Count < 2) break;
                    for (var i = 1; i < poly.Vertices.Count; i++)
                        sb.AppendLine(LineSvg(poly.Vertices[i - 1], poly.Vertices[i], pageH, color));
                    if (poly.Closed && poly.Vertices.Count > 2)
                        sb.AppendLine(LineSvg(poly.Vertices[^1], poly.Vertices[0], pageH, color));
                    break;
            }
        }

        sb.Append("  <!-- geometry bounds ").Append(bounds).AppendLine(" -->");
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static string LineSvg(Point2D a, Point2D b, double pageH, string color) =>
        "  <line x1=\"" + a.X.ToString("F3") + "\" y1=\"" + (pageH - a.Y).ToString("F3") +
        "\" x2=\"" + b.X.ToString("F3") + "\" y2=\"" + (pageH - b.Y).ToString("F3") +
        "\" stroke=\"" + color + "\" stroke-width=\"0.15\"/>";

    private static string PenColor(int pen) => pen switch
    {
        1 => "#111",
        2 => "#333",
        3 => "#555",
        7 => "#a00",
        8 => "#06c",
        _ => "#222"
    };
}
