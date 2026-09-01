namespace PNC1050.Paper;

using PNC1050.Core;

/// <summary>
/// Calculates origin, margins, printable area, scaling, rotation, and centering for a paper size.
/// </summary>
public sealed class PaperLayoutCalculator
{
    public double ComputeUniformScaleToFit(BoundingBox geometry, PaperSize paper)
    {
        var printable = paper.PrintableArea;
        if (geometry.Width <= 0 || geometry.Height <= 0)
            return 1.0;
        var sx = printable.Width / geometry.Width;
        var sy = printable.Height / geometry.Height;
        return Math.Min(sx, sy);
    }

    public Point2D ComputeCenteringOffset(BoundingBox scaledGeometry, PaperSize paper)
    {
        var printable = paper.PrintableArea;
        var ox = printable.MinX + (printable.Width - scaledGeometry.Width) / 2 - scaledGeometry.MinX;
        var oy = printable.MinY + (printable.Height - scaledGeometry.Height) / 2 - scaledGeometry.MinY;
        return new Point2D(ox, oy);
    }
}
