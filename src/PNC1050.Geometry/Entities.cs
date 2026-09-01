namespace PNC1050.Geometry;

using PNC1050.Core;

public abstract record GeometryEntity(int PenNumber = 1);

public sealed record LineEntity(Point2D Start, Point2D End, int PenNumber = 1)
    : GeometryEntity(PenNumber);

public sealed record PolylineEntity(IReadOnlyList<Point2D> Vertices, bool Closed = false, int PenNumber = 1)
    : GeometryEntity(PenNumber);

public sealed record ArcEntity(
    Point2D Center,
    double RadiusMm,
    double StartAngleDeg,
    double EndAngleDeg,
    bool CounterClockwise = true,
    int PenNumber = 1) : GeometryEntity(PenNumber);

public sealed record CircleEntity(Point2D Center, double RadiusMm, int PenNumber = 1)
    : GeometryEntity(PenNumber);

public sealed record EllipseEntity(
    Point2D Center,
    double RadiusXMm,
    double RadiusYMm,
    double RotationDeg = 0,
    int PenNumber = 1) : GeometryEntity(PenNumber);

/// <summary>Vectorized text stored as stroke polylines (preferred fallback for AutoCAD fonts).</summary>
public sealed record VectorTextEntity(IReadOnlyList<PolylineEntity> Strokes, int PenNumber = 1)
    : GeometryEntity(PenNumber);

public sealed record HatchEntity(
    IReadOnlyList<LineEntity> Lines,
    double SpacingMm,
    int PenNumber = 1) : GeometryEntity(PenNumber);
