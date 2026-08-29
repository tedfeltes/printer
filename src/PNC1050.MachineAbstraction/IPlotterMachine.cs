namespace PNC1050.MachineAbstraction;

using PNC1050.Core;

/// <summary>
/// Device-agnostic plotter abstraction. Geometry engines must depend on this,
/// not on PNC-1050-specific protocol details.
/// </summary>
public interface IPlotterMachine
{
    string DeviceId { get; }
    string DisplayName { get; }

    void Initialize();
    void Terminate();
    void PenUp();
    void PenDown();
    void MoveTo(Point2D pointMm);
    void LineTo(Point2D pointMm);
    void SelectPen(int penNumber);
    void SetOrigin(Point2D pointMm);
    void SetScale(double scaleX, double scaleY);
    void SetRotation(double angleDegrees);
    void SetVelocity(double cmPerSec);

    string GetEncodedStream();
    void Clear();
}
