namespace PNC1050.Geometry;

using PNC1050.Core;

public sealed class VectorDocument
{
    private readonly List<GeometryEntity> _entities = new();

    public string? SourceFileName { get; set; }
    public string? LayoutName { get; set; }
    public IReadOnlyList<GeometryEntity> Entities => _entities;

    public void Add(GeometryEntity entity) => _entities.Add(entity);
    public void AddRange(IEnumerable<GeometryEntity> entities) => _entities.AddRange(entities);
    public void Clear() => _entities.Clear();

    public int Count => _entities.Count;

    public BoundingBox GetBoundingBox()
    {
        var points = new List<Point2D>();
        foreach (var entity in _entities)
            CollectPoints(entity, points);
        return BoundingBox.FromPoints(points);
    }

    public int EstimateVectorCount()
    {
        var count = 0;
        foreach (var e in _entities)
        {
            count += e switch
            {
                LineEntity => 1,
                PolylineEntity p => Math.Max(0, p.Vertices.Count - 1),
                ArcEntity => 1,
                CircleEntity => 1,
                EllipseEntity => 1,
                VectorTextEntity t => t.Strokes.Sum(s => Math.Max(0, s.Vertices.Count - 1)),
                HatchEntity h => h.Lines.Count,
                _ => 1
            };
        }
        return count;
    }

    private static void CollectPoints(GeometryEntity entity, List<Point2D> points)
    {
        switch (entity)
        {
            case LineEntity line:
                points.Add(line.Start);
                points.Add(line.End);
                break;
            case PolylineEntity poly:
                points.AddRange(poly.Vertices);
                break;
            case ArcEntity arc:
                points.Add(arc.Center.Offset(-arc.RadiusMm, -arc.RadiusMm));
                points.Add(arc.Center.Offset(arc.RadiusMm, arc.RadiusMm));
                break;
            case CircleEntity circle:
                points.Add(circle.Center.Offset(-circle.RadiusMm, -circle.RadiusMm));
                points.Add(circle.Center.Offset(circle.RadiusMm, circle.RadiusMm));
                break;
            case EllipseEntity ell:
                var r = Math.Max(ell.RadiusXMm, ell.RadiusYMm);
                points.Add(ell.Center.Offset(-r, -r));
                points.Add(ell.Center.Offset(r, r));
                break;
            case VectorTextEntity text:
                foreach (var s in text.Strokes)
                    points.AddRange(s.Vertices);
                break;
            case HatchEntity hatch:
                foreach (var l in hatch.Lines)
                {
                    points.Add(l.Start);
                    points.Add(l.End);
                }
                break;
        }
    }
}
