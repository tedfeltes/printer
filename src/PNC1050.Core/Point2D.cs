namespace PNC1050.Core;

public readonly record struct Point2D(double X, double Y)
{
    public static Point2D Origin => new(0, 0);

    public double DistanceTo(Point2D other)
    {
        var dx = X - other.X;
        var dy = Y - other.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    public Point2D Offset(double dx, double dy) => new(X + dx, Y + dy);

    public override string ToString() => $"({X:F4}, {Y:F4})";
}
