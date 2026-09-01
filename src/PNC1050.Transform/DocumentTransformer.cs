namespace PNC1050.Transform;

using PNC1050.Core;
using PNC1050.Geometry;

public static class DocumentTransformer
{
    public static VectorDocument Transform(VectorDocument source, CoordinateTransform transform)
    {
        var result = new VectorDocument
        {
            SourceFileName = source.SourceFileName,
            LayoutName = source.LayoutName
        };

        foreach (var entity in source.Entities)
            result.Add(TransformEntity(entity, transform));

        return result;
    }

    private static GeometryEntity TransformEntity(GeometryEntity entity, CoordinateTransform t) =>
        entity switch
        {
            LineEntity line => new LineEntity(t.Transform(line.Start), t.Transform(line.End), line.PenNumber),
            PolylineEntity poly => new PolylineEntity(
                poly.Vertices.Select(t.Transform).ToList(), poly.Closed, poly.PenNumber),
            ArcEntity arc => FlattenThenTransform(arc, t),
            CircleEntity circle => FlattenThenTransform(circle, t),
            EllipseEntity ell => FlattenThenTransform(ell, t),
            VectorTextEntity text => new VectorTextEntity(
                text.Strokes.Select(s => (PolylineEntity)TransformEntity(s, t)).ToList(),
                text.PenNumber),
            HatchEntity hatch => new HatchEntity(
                hatch.Lines.Select(l => (LineEntity)TransformEntity(l, t)).ToList(),
                hatch.SpacingMm, hatch.PenNumber),
            _ => entity
        };

    private static GeometryEntity FlattenThenTransform(GeometryEntity curve, CoordinateTransform t)
    {
        var approx = new CurveApproximator();
        var flattened = curve switch
        {
            ArcEntity a => approx.ApproximateArc(a),
            CircleEntity c => approx.ApproximateCircle(c),
            EllipseEntity e => approx.ApproximateEllipse(e),
            _ => throw new InvalidOperationException()
        };
        return TransformEntity(flattened, t);
    }
}
