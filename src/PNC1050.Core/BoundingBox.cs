namespace PNC1050.Core;

public readonly record struct BoundingBox(double MinX, double MinY, double MaxX, double MaxY)
{
    public double Width => MaxX - MinX;
    public double Height => MaxY - MinY;

    public static BoundingBox FromPoints(IEnumerable<Point2D> points)
    {
        var list = points as IList<Point2D> ?? points.ToList();
        if (list.Count == 0)
            return new BoundingBox(0, 0, 0, 0);

        var minX = list.Min(p => p.X);
        var minY = list.Min(p => p.Y);
        var maxX = list.Max(p => p.X);
        var maxY = list.Max(p => p.Y);
        return new BoundingBox(minX, minY, maxX, maxY);
    }

    public bool Contains(Point2D point) =>
        point.X >= MinX && point.X <= MaxX && point.Y >= MinY && point.Y <= MaxY;

    public bool Exceeds(BoundingBox limits) =>
        MinX < limits.MinX || MinY < limits.MinY || MaxX > limits.MaxX || MaxY > limits.MaxY;
}
