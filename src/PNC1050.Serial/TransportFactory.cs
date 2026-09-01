namespace PNC1050.Serial;

using PNC1050.Logging;

/// <summary>Creates the transport matching <see cref="SerialSettings.Transport"/>.</summary>
public static class TransportFactory
{
    public static ISerialTransport Create(SerialSettings settings, PlotLogger? logger = null, bool dryRun = false)
    {
        if (dryRun)
            return new NullSerialTransport(settings, logger);

        return settings.Transport switch
        {
            TransportMode.TcpRaw => new TcpSerialTransport(settings, logger),
            _ => new SerialTransport(settings, logger)
        };
    }
}
