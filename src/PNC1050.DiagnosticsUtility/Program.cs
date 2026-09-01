using PNC1050.Configuration;
using PNC1050.Core;
using PNC1050.Diagnostics;
using PNC1050.Logging;
using PNC1050.Serial;

Console.WriteLine("PNC-1050 Diagnostics");
Console.WriteLine();

var store = new ConfigurationStore();
var config = store.Load();
var device = config.GetActiveDevice();
if (device is null)
{
    Console.Error.WriteLine("No device configured.");
    return 1;
}

using var logger = new PlotLogger(config.LogDirectory);
var diagnostics = new DiagnosticsService(logger);

Console.WriteLine("1) Show current settings / snapshot");
Console.WriteLine("2) Test connection");
Console.WriteLine("3) Export communication log");
Console.Write("> ");
var choice = Console.ReadLine()?.Trim();

switch (choice)
{
    case "1":
    {
        using var transport = new NullSerialTransport(device.Serial, logger);
        var snap = diagnostics.Capture(transport, "Idle");
        Console.WriteLine(diagnostics.FormatReport(snap));
        break;
    }
    case "2":
    {
        try
        {
            using var transport = TransportFactory.Create(device.Serial, logger);
            var msg = await transport.TestConnectionAsync();
            Console.WriteLine(msg);
            var snap = diagnostics.Capture(transport, "Connected");
            Console.WriteLine(diagnostics.FormatReport(snap));
            Console.WriteLine("Communication log:");
            foreach (var line in logger.GetEntries())
                Console.WriteLine(line);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex is PlotException pe ? pe.ToUserMessage() : ex.Message);
            return 2;
        }
        break;
    }
    case "3":
    {
        var path = Path.Combine(config.LogDirectory, $"diagnostics-export-{DateTime.Now:yyyyMMdd-HHmmss}.log");
        Directory.CreateDirectory(config.LogDirectory);
        logger.Info($"Export requested for device {device.DisplayName}");
        logger.Info($"Driver {VersionInfo.DriverVersion}");
        logger.ExportTo(path);
        Console.WriteLine($"Exported: {path}");
        break;
    }
}

return 0;
