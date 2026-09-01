namespace PNC1050.CammGl3;

using System.Globalization;
using System.Text;
using PNC1050.Core;
using PNC1050.MachineAbstraction;

/// <summary>
/// Encodes abstract machine commands into CAMM-GL III Mode 2 instruction strings.
/// Coordinates are converted from millimeters to machine units (0.025 mm/step).
/// Source: Roland PNC-1050 User's Manual Ch. 4.1 (mode 2).
/// </summary>
public sealed class CammGl3Encoder : IPlotterMachine
{
    private readonly StringBuilder _buffer = new();
    private bool _penDown;
    private int _currentPen = -1;

    public string DeviceId { get; }
    public string DisplayName { get; }
    public bool UseNativeCirclesAndArcs { get; set; }

    public CammGl3Encoder(string deviceId = "PNC-1050", string displayName = "PNC-1050")
    {
        DeviceId = deviceId;
        DisplayName = displayName;
    }

    public void Clear()
    {
        _buffer.Clear();
        _penDown = false;
        _currentPen = -1;
    }

    public void Initialize()
    {
        // IN; — Initialize (Manual mode 2)
        Append("IN;");
        // Absolute plotting mode
        Append("PA;");
        _penDown = false;
    }

    public void Terminate()
    {
        Append("PU;");
        _penDown = false;
    }

    public void PenUp()
    {
        Append("PU;");
        _penDown = false;
    }

    public void PenDown()
    {
        Append("PD;");
        _penDown = true;
    }

    public void MoveTo(Point2D pointMm)
    {
        var (x, y) = ToMachine(pointMm);
        // PU x,y; — Tool Up with absolute move (Manual: PU)
        Append($"PU{x},{y};");
        _penDown = false;
    }

    public void LineTo(Point2D pointMm)
    {
        var (x, y) = ToMachine(pointMm);
        // PD x,y; — Tool Down with absolute move (Manual: PD)
        Append($"PD{x},{y};");
        _penDown = true;
    }

    public void SelectPen(int penNumber)
    {
        if (penNumber < DeviceConstants.MinPenNumber || penNumber > DeviceConstants.MaxPenNumber)
            throw new PlotException(PlotErrorCode.InvalidPenSelection,
                $"Invalid pen number {penNumber}. PNC-1050 supports pens {DeviceConstants.MinPenNumber}–{DeviceConstants.MaxPenNumber}.");

        if (penNumber == _currentPen)
            return;

        // SP is the standard Mode-2/HP-GL select-pen mnemonic used by CAMM-GL III Mode 2 hosts.
        // Panel must have P-CHANGE set to EFFECT for operator pen changes (Manual §3.2 (6)).
        Append($"SP{penNumber};");
        _currentPen = penNumber;
        _penDown = false;
    }

    public void SetOrigin(Point2D pointMm)
    {
        // IP establishes P1 (origin reference). Manual: IP P1x,P1y,P2x,P2y;
        var (x, y) = ToMachine(pointMm);
        Append($"IP{x},{y},{x + 1},{y + 1};");
    }

    public void SetScale(double scaleX, double scaleY)
    {
        // SC is documented; physical calibration is applied in CoordinateTransform before encoding.
        // Emitting SC here is reserved for advanced mode; default pipeline applies scale in software.
        _ = scaleX;
        _ = scaleY;
    }

    public void SetRotation(double angleDegrees)
    {
        // Rotation is applied mathematically in CoordinateTransform (spec §11).
        // Machine panel RO-0 / RO-90 is a hardware option (Manual §3.2 (3)).
        _ = angleDegrees;
    }

    public void SetVelocity(double cmPerSec)
    {
        var v = (int)Math.Clamp(Math.Round(cmPerSec), 1, DeviceConstants.MaxToolSpeedCmPerSec);
        // VS v; — Velocity Select (Manual mode 2)
        Append($"VS{v};");
    }

    /// <summary>Native circle when enabled: CI r(,Ød); (Manual mode 2).</summary>
    public void Circle(double radiusMm, double chordToleranceDeg = 5)
    {
        var r = Units.MmToMachineUnits(radiusMm);
        Append($"CI{r},{Format(chordToleranceDeg)};");
    }

    /// <summary>Native arc absolute: AA x,y,Øc(,Ød); (Manual mode 2).</summary>
    public void ArcAbsolute(Point2D centerMm, double centerAngleDeg, double chordToleranceDeg = 5)
    {
        var (x, y) = ToMachine(centerMm);
        Append($"AA{x},{y},{Format(centerAngleDeg)},{Format(chordToleranceDeg)};");
    }

    public bool IsPenDown => _penDown;

    public string GetEncodedStream() => _buffer.ToString();

    public void Encode(IEnumerable<MachineCommand> commands)
    {
        foreach (var cmd in commands)
        {
            switch (cmd)
            {
                case InitializeCommand: Initialize(); break;
                case TerminateCommand: Terminate(); break;
                case PenUpCommand: PenUp(); break;
                case PenDownCommand: PenDown(); break;
                case MoveToCommand m: MoveTo(m.PointMm); break;
                case LineToCommand l: LineTo(l.PointMm); break;
                case SelectPenCommand s: SelectPen(s.PenNumber); break;
                case SetOriginCommand o: SetOrigin(o.PointMm); break;
                case SetScaleCommand sc: SetScale(sc.ScaleX, sc.ScaleY); break;
                case SetRotationCommand r: SetRotation(r.AngleDegrees); break;
                case SetVelocityCommand v: SetVelocity(v.CmPerSec); break;
            }
        }
    }

    private static (int x, int y) ToMachine(Point2D mm) =>
        (Units.MmToMachineUnits(mm.X), Units.MmToMachineUnits(mm.Y));

    private static string Format(double value) =>
        value.ToString("0.####", CultureInfo.InvariantCulture);

    private void Append(string command) => _buffer.Append(command);
}
