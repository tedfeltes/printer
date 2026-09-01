using System.IO.Ports;
using PNC1050.Configuration;
using PNC1050.Core;
using PNC1050.Logging;
using PNC1050.Pens;
using PNC1050.Serial;

Console.WriteLine("PNC-1050 Driver Configuration");
Console.WriteLine($"Version {VersionInfo.Version}");
Console.WriteLine();

var store = new ConfigurationStore();
var config = store.Load();

while (true)
{
    var device = config.GetActiveDevice();
    Console.WriteLine("=== GENERAL ===");
    Console.WriteLine($"Active device: {device?.DisplayName ?? "(none)"} ({device?.Id})");
    Console.WriteLine($"Model: {device?.Model}");
    Console.WriteLine();
    Console.WriteLine("1) List devices");
    Console.WriteLine("2) Add device");
    Console.WriteLine("3) Select active device");
    Console.WriteLine("4) Configure serial / Test Connection");
    Console.WriteLine("5) Configure paper");
    Console.WriteLine("6) Configure pens");
    Console.WriteLine("7) Advanced settings");
    Console.WriteLine("8) Save");
    Console.WriteLine("9) Exit");
    Console.Write("> ");
    var choice = Console.ReadLine()?.Trim();

    switch (choice)
    {
        case "1":
            foreach (var d in config.Devices)
                Console.WriteLine($"  [{(d.Id == config.ActiveDeviceId ? "*" : " ")}] {d.DisplayName}  port={d.Serial.PortName}  calX={d.Calibration.ScaleX:F6}");
            break;

        case "2":
            Console.Write("Display name (e.g. PNC-1050 - Office): ");
            var name = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(name)) break;
            var profile = new DeviceProfile { DisplayName = name };
            config.Devices.Add(profile);
            config.ActiveDeviceId = profile.Id;
            Console.WriteLine("Device added and selected.");
            break;

        case "3":
            for (var i = 0; i < config.Devices.Count; i++)
                Console.WriteLine($"  {i + 1}) {config.Devices[i].DisplayName}");
            Console.Write("Select #: ");
            if (int.TryParse(Console.ReadLine(), out var idx) && idx >= 1 && idx <= config.Devices.Count)
            {
                config.ActiveDeviceId = config.Devices[idx - 1].Id;
                Console.WriteLine("Active device updated.");
            }
            break;

        case "4":
            if (device is null) { Console.WriteLine("No device."); break; }
            Console.WriteLine("Transport: 1=LocalSerial 2=TcpRaw");
            Console.Write($"Choice [{(device.Serial.Transport == TransportMode.TcpRaw ? 2 : 1)}]: ");
            if (int.TryParse(Console.ReadLine(), out var tm) && tm is 1 or 2)
                device.Serial.Transport = tm == 2 ? TransportMode.TcpRaw : TransportMode.LocalSerial;

            if (device.Serial.Transport == TransportMode.TcpRaw)
            {
                Console.Write($"TCP host [{device.Serial.TcpHost}]: ");
                var host = Console.ReadLine()?.Trim();
                if (!string.IsNullOrWhiteSpace(host)) device.Serial.TcpHost = host;
                Console.Write($"TCP port [{device.Serial.TcpPort}]: ");
                if (int.TryParse(Console.ReadLine(), out var tp)) device.Serial.TcpPort = tp;
            }
            else
            {
                var ports = SerialTransport.ListAvailablePorts();
                Console.WriteLine("Available COM ports:");
                if (ports.Length == 0) Console.WriteLine("  (none detected — connect USB-to-RS-232C adapter)");
                foreach (var p in ports) Console.WriteLine($"  {p}");
                Console.Write($"Port [{device.Serial.PortName}]: ");
                var port = Console.ReadLine()?.Trim();
                if (!string.IsNullOrWhiteSpace(port)) device.Serial.PortName = port;
            }

            Console.Write($"Baud [{device.Serial.BaudRate}]: ");
            if (int.TryParse(Console.ReadLine(), out var baud)) device.Serial.BaudRate = baud;

            Console.WriteLine("Flow control: 1=Hardware (required on COM/bridge) 2=XOnXOff (unsupported) 3=None");
            Console.Write($"Choice [{(int)device.Serial.FlowControl + 1}]: ");
            if (int.TryParse(Console.ReadLine(), out var fc) && fc is >= 1 and <= 3)
                device.Serial.FlowControl = (FlowControlMode)(fc - 1);
            var flowWarn = device.Serial.ValidateFlowControlPolicy();
            if (flowWarn is not null)
                Console.WriteLine($"WARNING: {flowWarn}");

            device.Serial.DataBits = 8;
            device.Serial.Parity = Parity.None;
            device.Serial.StopBits = StopBits.One;

            Console.WriteLine();
            Console.WriteLine("PNC-1050 Connection Test");
            Console.WriteLine(device.Serial.Describe());
            Console.Write("[TEST CONNECTION] Run now? (y/N): ");
            if (string.Equals(Console.ReadLine()?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
            {
                using var logger = new PlotLogger();
                try
                {
                    using var transport = TransportFactory.Create(device.Serial, logger);
                    var result = await transport.TestConnectionAsync();
                    Console.WriteLine(result);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex is PlotException pe ? pe.ToUserMessage() : ex.Message);
                }
            }
            break;

        case "5":
            if (device is null) break;
            Console.WriteLine("Configured paper sizes:");
            foreach (var p in device.PaperSizes)
                Console.WriteLine($"  {p.Name}: {p.WidthMm:F2} x {p.HeightMm:F2} mm  printable≈{(p.WidthMm - p.MarginLeftMm - p.MarginRightMm):F1} x {(p.HeightMm - p.MarginTopMm - p.MarginBottomMm):F1}");
            Console.Write("Add custom? name,widthMm,lengthMm (or Enter to skip): ");
            var custom = Console.ReadLine()?.Trim();
            if (!string.IsNullOrWhiteSpace(custom))
            {
                var parts = custom.Split(',');
                if (parts.Length == 3 &&
                    double.TryParse(parts[1], out var w) &&
                    double.TryParse(parts[2], out var h))
                {
                    device.PaperSizes.Add(new PaperSizeDto
                    {
                        Name = parts[0].Trim(),
                        WidthMm = w,
                        HeightMm = h,
                        IsCustom = true
                    });
                    Console.WriteLine("Custom paper added.");
                }
            }
            break;

        case "6":
            if (device is null) break;
            foreach (var pen in device.Pens)
                Console.WriteLine($"  Pen {pen.Number}: {pen.WidthMm:F2} mm  {pen.Color}  {(pen.Enabled ? "enabled" : "disabled")}  — {pen.Description}");
            break;

        case "7":
            if (device is null) break;
            Console.WriteLine($"CAMM-GL mode: {device.CammGlMode}");
            Console.WriteLine($"Curve tolerance mm: {device.CurveToleranceMm}");
            Console.WriteLine($"Chunk bytes: {device.TransmissionChunkBytes}");
            Console.WriteLine($"Timeout ms: {device.TransmissionTimeoutMs}");
            Console.WriteLine($"Pen sort: {device.PenSortMode} (0=None 1=ByNumber 2=ByTotalLength)");
            Console.Write($"Curve tolerance [{device.CurveToleranceMm}]: ");
            if (double.TryParse(Console.ReadLine(), out var tol)) device.CurveToleranceMm = tol;
            Console.Write($"Pen sort mode [{(int)device.PenSortMode}]: ");
            if (int.TryParse(Console.ReadLine(), out var sortMode) &&
                Enum.IsDefined(typeof(PenSortMode), sortMode))
                device.PenSortMode = (PenSortMode)sortMode;
            break;

        case "8":
            store.Save(config);
            Console.WriteLine($"Saved: {store.ConfigPath}");
            break;

        case "9":
            store.Save(config);
            return 0;
    }

    Console.WriteLine();
}
