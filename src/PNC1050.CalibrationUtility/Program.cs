using System.Text;
using PNC1050.Calibration;
using PNC1050.CammGl3;
using PNC1050.Configuration;
using PNC1050.Core;
using PNC1050.Logging;
using PNC1050.Serial;

Console.WriteLine("PNC-1050 Calibration Utility");
Console.WriteLine();

var store = new ConfigurationStore();
var config = store.Load();
var device = config.GetActiveDevice();
if (device is null)
{
    Console.Error.WriteLine("No device configured. Run PNC1050.ConfigUtility first.");
    return 1;
}

Console.WriteLine($"Device: {device.DisplayName}");
Console.WriteLine($"Current calibration: scale_x={device.Calibration.ScaleX:F6} scale_y={device.Calibration.ScaleY:F6}");
Console.WriteLine();
Console.WriteLine("1) Generate calibration pattern (CAMM-GL III file)");
Console.WriteLine("2) Enter measured distances and update calibration");
Console.WriteLine("3) Plot calibration pattern to device (or --dry-run)");
Console.Write("> ");
var choice = Console.ReadLine()?.Trim();

switch (choice)
{
    case "1":
    case "3":
    {
        var pattern = CalibrationPattern.Create();
        var converter = new GeometryToMachine();
        var commands = converter.Convert(pattern);
        var encoder = new CammGl3Encoder();
        encoder.Encode(commands);
        var camm = encoder.GetEncodedStream();
        var outPath = Path.Combine(config.SpoolDirectory, "PNC1050_CALIBRATION.camm");
        Directory.CreateDirectory(config.SpoolDirectory);
        await File.WriteAllTextAsync(outPath, camm, Encoding.ASCII);
        Console.WriteLine($"Wrote {outPath}");
        Console.WriteLine($"Pattern includes: {CalibrationPattern.HorizontalLineMm} mm H, {CalibrationPattern.VerticalLineMm} mm V, {CalibrationPattern.SquareMm} mm square, crosshair, origin.");

        if (choice == "3")
        {
            Console.Write("Dry-run only? (Y/n): ");
            var dry = !string.Equals(Console.ReadLine()?.Trim(), "n", StringComparison.OrdinalIgnoreCase);
            using var logger = new PlotLogger(config.LogDirectory);
            ISerialTransport transport = dry
                ? new NullSerialTransport(device.Serial, logger)
                : new SerialTransport(device.Serial, logger);
            await transport.OpenAsync();
            await transport.WriteControlledAsync(camm);
            await transport.CloseAsync();
            Console.WriteLine(dry ? "Dry-run transmission complete." : "Calibration pattern sent to PNC-1050.");
        }
        break;
    }
    case "2":
    {
        Console.Write($"Nominal X mm [{CalibrationPattern.HorizontalLineMm}]: ");
        var nxIn = Console.ReadLine();
        var nx = string.IsNullOrWhiteSpace(nxIn) ? CalibrationPattern.HorizontalLineMm : double.Parse(nxIn!);
        Console.Write($"Nominal Y mm [{CalibrationPattern.VerticalLineMm}]: ");
        var nyIn = Console.ReadLine();
        var ny = string.IsNullOrWhiteSpace(nyIn) ? CalibrationPattern.VerticalLineMm : double.Parse(nyIn!);
        Console.Write("Measured X mm: ");
        var mx = double.Parse(Console.ReadLine()!);
        Console.Write("Measured Y mm: ");
        var my = double.Parse(Console.ReadLine()!);

        device.Calibration = CalibrationCalculator.FromMeasured(nx, ny, mx, my, device.Calibration);
        store.Save(config);

        var errX = CalibrationCalculator.DimensionalErrorPercent(nx, mx);
        var errY = CalibrationCalculator.DimensionalErrorPercent(ny, my);
        Console.WriteLine();
        Console.WriteLine("PNC1050_CALIBRATION");
        Console.WriteLine($"scale_x={device.Calibration.ScaleX:F6}");
        Console.WriteLine($"scale_y={device.Calibration.ScaleY:F6}");
        Console.WriteLine($"offset_x={device.Calibration.OffsetX:F3}");
        Console.WriteLine($"offset_y={device.Calibration.OffsetY:F3}");
        Console.WriteLine($"Dimensional error before correction: X={errX:F3}% Y={errY:F3}%");
        Console.WriteLine("Saved.");
        break;
    }
    default:
        Console.WriteLine("Unknown option.");
        return 2;
}

return 0;
