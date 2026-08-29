namespace PNC1050.MachineAbstraction;

using PNC1050.Core;

public abstract record MachineCommand;

public sealed record InitializeCommand : MachineCommand;
public sealed record TerminateCommand : MachineCommand;
public sealed record PenUpCommand : MachineCommand;
public sealed record PenDownCommand : MachineCommand;
public sealed record MoveToCommand(Point2D PointMm) : MachineCommand;
public sealed record LineToCommand(Point2D PointMm) : MachineCommand;
public sealed record SelectPenCommand(int PenNumber) : MachineCommand;
public sealed record SetOriginCommand(Point2D PointMm) : MachineCommand;
public sealed record SetScaleCommand(double ScaleX, double ScaleY) : MachineCommand;
public sealed record SetRotationCommand(double AngleDegrees) : MachineCommand;
public sealed record SetVelocityCommand(double CmPerSec) : MachineCommand;
