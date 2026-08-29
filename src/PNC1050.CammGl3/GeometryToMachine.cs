namespace PNC1050.CammGl3;

using PNC1050.Core;
using PNC1050.Geometry;
using PNC1050.MachineAbstraction;

/// <summary>
/// Converts vector geometry into abstract machine commands (protocol-independent).
/// </summary>
public sealed class GeometryToMachine
{
    private readonly CurveApproximator _approximator = new();

    public double CurveToleranceMm
    {
        get => _approximator.CurveToleranceMm;
        set => _approximator.CurveToleranceMm = value;
    }

    public IReadOnlyList<MachineCommand> Convert(VectorDocument document)
    {
        var commands = new List<MachineCommand>
        {
            new InitializeCommand()
        };

        var currentPen = -1;
        foreach (var entity in document.Entities)
        {
            if (entity.PenNumber != currentPen)
            {
                commands.Add(new SelectPenCommand(entity.PenNumber));
                currentPen = entity.PenNumber;
            }

            switch (entity)
            {
                case LineEntity line:
                    commands.Add(new MoveToCommand(line.Start));
                    commands.Add(new LineToCommand(line.End));
                    break;

                case PolylineEntity poly:
                    if (poly.Vertices.Count == 0) break;
                    commands.Add(new MoveToCommand(poly.Vertices[0]));
                    for (var i = 1; i < poly.Vertices.Count; i++)
                        commands.Add(new LineToCommand(poly.Vertices[i]));
                    if (poly.Closed && poly.Vertices.Count > 1)
                        commands.Add(new LineToCommand(poly.Vertices[0]));
                    break;

                case ArcEntity arc:
                    EmitPolyline(commands, _approximator.ApproximateArc(arc));
                    break;

                case CircleEntity circle:
                    EmitPolyline(commands, _approximator.ApproximateCircle(circle));
                    break;

                case EllipseEntity ellipse:
                    EmitPolyline(commands, _approximator.ApproximateEllipse(ellipse));
                    break;

                case VectorTextEntity text:
                    foreach (var stroke in text.Strokes)
                        EmitPolyline(commands, stroke);
                    break;

                case HatchEntity hatch:
                    foreach (var line in hatch.Lines)
                    {
                        commands.Add(new MoveToCommand(line.Start));
                        commands.Add(new LineToCommand(line.End));
                    }
                    break;

                default:
                    throw new PlotException(PlotErrorCode.UnsupportedGeometry,
                        $"Unsupported geometry type: {entity.GetType().Name}");
            }
        }

        commands.Add(new TerminateCommand());
        return commands;
    }

    private static void EmitPolyline(List<MachineCommand> commands, PolylineEntity poly)
    {
        if (poly.Vertices.Count == 0) return;
        commands.Add(new MoveToCommand(poly.Vertices[0]));
        for (var i = 1; i < poly.Vertices.Count; i++)
            commands.Add(new LineToCommand(poly.Vertices[i]));
        if (poly.Closed && poly.Vertices.Count > 1)
            commands.Add(new LineToCommand(poly.Vertices[0]));
    }
}
