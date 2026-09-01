using PNC1050.Core;

namespace PNC1050.Serial;

/// <summary>
/// Parses classic Roland installer Port= strings
/// (e.g. <c>,9600,N,8,1,H</c>) the same way the setup.ini-driven installer does.
/// </summary>
public static class RolandPortString
{
    public sealed record Parsed(
        string PreferredPort,
        int BaudRate,
        string ParityName,
        int DataBits,
        string StopBitsName,
        FlowControlMode FlowControl,
        string Raw);

    /// <summary>
    /// Format: <c>[&lt;port&gt;],&lt;baud&gt;,&lt;N|O|E&gt;,&lt;databits&gt;,&lt;1|1.5|2&gt;,&lt;H|X|-&gt;</c>
    /// </summary>
    public static Parsed Parse(string portString)
    {
        if (string.IsNullOrWhiteSpace(portString))
            throw new PlotException(PlotErrorCode.ConfigurationError, "Port string is empty.");

        var parts = portString.Split(',');
        if (parts.Length < 6)
            throw new PlotException(PlotErrorCode.ConfigurationError,
                $"Invalid Port string '{portString}'. Expected ,baud,parity,databits,stop,handshake");

        var preferred = parts[0].Trim();
        if (!int.TryParse(parts[1].Trim(), out var baud))
            throw new PlotException(PlotErrorCode.ConfigurationError, $"Invalid baud in Port string '{portString}'.");

        var parityChar = parts[2].Trim().ToUpperInvariant();
        var parity = parityChar switch
        {
            "N" => "None",
            "O" => "Odd",
            "E" => "Even",
            _ => "Even"
        };

        if (!int.TryParse(parts[3].Trim(), out var dataBits))
            throw new PlotException(PlotErrorCode.ConfigurationError, $"Invalid data bits in Port string '{portString}'.");

        var stopRaw = parts[4].Trim();
        var stop = stopRaw switch
        {
            "1" => "One",
            "1.5" => "OnePointFive",
            _ => "Two"
        };

        // H = Hardware (0x48), X = Xon/Xoff (0x58), else None — matches installer branch.
        var hs = parts[5].Trim().ToUpperInvariant();
        var flow = hs switch
        {
            "H" => FlowControlMode.Hardware,
            "X" => FlowControlMode.XOnXOff,
            _ => FlowControlMode.None
        };

        return new Parsed(preferred, baud, parity, dataBits, stop, flow, portString);
    }

    public static void ApplyTo(SerialSettings settings, Parsed parsed)
    {
        if (!string.IsNullOrWhiteSpace(parsed.PreferredPort))
            settings.PortName = parsed.PreferredPort;
        settings.BaudRate = parsed.BaudRate;
        settings.DataBits = parsed.DataBits;
        settings.FlowControl = parsed.FlowControl;
        settings.Parity = parsed.ParityName switch
        {
            "Odd" => System.IO.Ports.Parity.Odd,
            "Even" => System.IO.Ports.Parity.Even,
            "Mark" => System.IO.Ports.Parity.Mark,
            "Space" => System.IO.Ports.Parity.Space,
            _ => System.IO.Ports.Parity.None
        };
        settings.StopBits = parsed.StopBitsName switch
        {
            "OnePointFive" => System.IO.Ports.StopBits.OnePointFive,
            "Two" => System.IO.Ports.StopBits.Two,
            _ => System.IO.Ports.StopBits.One
        };
    }

    /// <summary>Canonical PNC-1050 default from setup.ini / DCF.</summary>
    public const string Pnc1050Default = ",9600,N,8,1,H";
}
