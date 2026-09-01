using System.IO.Ports;
using System.Net;
using System.Net.Sockets;
using PNC1050.Core;
using PNC1050.Logging;
using PNC1050.Serial;

/// <summary>
/// Office LAN bridge: raw TCP listen → local RS-232 COM (USB adapter attached here).
/// Plotting PCs use TransportMode=TcpRaw pointing at this host:port.
/// </summary>

Console.WriteLine($"{VersionInfo.ProductName} TCP↔Serial Bridge {VersionInfo.Version}");
Console.WriteLine("Raw TCP → RS-232C (no Telnet / RFC2217). Hardware handshake on COM side.");
Console.WriteLine();

if (args.Length == 0 || args.Contains("-h") || args.Contains("--help"))
{
    PrintHelp();
    return args.Length == 0 ? 1 : 0;
}

string listen = "0.0.0.0:9100";
string com = "";
int baud = DeviceConstants.DefaultBaudRate;
var flow = FlowControlMode.Hardware;
string? logDir = null;

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--listen" when i + 1 < args.Length:
            listen = args[++i];
            break;
        case "--port" when i + 1 < args.Length:
            com = args[++i];
            break;
        case "--baud" when i + 1 < args.Length:
            baud = int.Parse(args[++i]);
            break;
        case "--flow" when i + 1 < args.Length:
            flow = Enum.Parse<FlowControlMode>(args[++i], ignoreCase: true);
            break;
        case "--log" when i + 1 < args.Length:
            logDir = args[++i];
            break;
    }
}

if (string.IsNullOrWhiteSpace(com))
{
    Console.Error.WriteLine("Missing --port COMx");
    PrintHelp();
    return 2;
}

if (!TryParseEndpoint(listen, out var ip, out var tcpPort))
{
    Console.Error.WriteLine($"Invalid --listen '{listen}'. Use host:port e.g. 0.0.0.0:9100");
    return 3;
}

var serial = new SerialSettings
{
    Transport = TransportMode.LocalSerial,
    PortName = com,
    BaudRate = baud,
    FlowControl = flow,
    ChunkSizeBytes = 256,
    InterChunkDelayMs = 0
};
var warn = serial.ValidateFlowControlPolicy();
if (warn is not null)
    Console.WriteLine($"WARNING: {warn}");

Directory.CreateDirectory(logDir ?? Path.Combine(Path.GetTempPath(), "PNC1050", "bridge-logs"));
using var logger = new PlotLogger(logDir ?? Path.Combine(Path.GetTempPath(), "PNC1050", "bridge-logs"));

var listener = new TcpListener(ip, tcpPort);
listener.Start();
Console.WriteLine($"Listening on {ip}:{tcpPort}");
Console.WriteLine($"Forwarding to {com} @ {baud} 8-N-1 Flow={flow}");
Console.WriteLine("Press Ctrl+C to stop.");
logger.Info($"Bridge listening {ip}:{tcpPort} → {com}");

var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

try
{
    while (!cts.IsCancellationRequested)
    {
        var acceptTask = listener.AcceptTcpClientAsync(cts.Token);
        TcpClient client;
        try
        {
            client = await acceptTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            break;
        }

        var remote = client.Client.RemoteEndPoint?.ToString() ?? "?";
        Console.WriteLine($"Client connected: {remote}");
        logger.Info($"Client connected: {remote}");
        _ = HandleClientAsync(client, serial, logger, cts.Token);
    }
}
finally
{
    listener.Stop();
    logger.Info("Bridge stopped");
}

return 0;

static async Task HandleClientAsync(TcpClient client, SerialSettings serialTemplate, PlotLogger logger, CancellationToken appToken)
{
    await using var clientDispose = client;
    SerialPort? port = null;
    try
    {
        await using var net = client.GetStream();
        port = new SerialPort();
        serialTemplate.ApplyTo(port);
        port.Open();
        logger.Info($"Opened {serialTemplate.PortName} for session");

        using var sessionCts = CancellationTokenSource.CreateLinkedTokenSource(appToken);
        var token = sessionCts.Token;

        // TCP → COM
        var tcpToCom = Task.Run(async () =>
        {
            var buffer = new byte[4096];
            while (!token.IsCancellationRequested)
            {
                var n = await net.ReadAsync(buffer.AsMemory(0, buffer.Length), token).ConfigureAwait(false);
                if (n <= 0) break;
                port.Write(buffer, 0, n);
            }
        }, token);

        // COM → TCP (optional status/echo; PNC-1050 rarely echoes, but keep path open)
        var comToTcp = Task.Run(async () =>
        {
            var buffer = new byte[1024];
            while (!token.IsCancellationRequested)
            {
                try
                {
                    if (port.BytesToRead <= 0)
                    {
                        await Task.Delay(20, token).ConfigureAwait(false);
                        continue;
                    }
                    var n = port.Read(buffer, 0, Math.Min(buffer.Length, port.BytesToRead));
                    if (n > 0)
                        await net.WriteAsync(buffer.AsMemory(0, n), token).ConfigureAwait(false);
                }
                catch (TimeoutException)
                {
                    // ignore idle
                }
            }
        }, token);

        var finished = await Task.WhenAny(tcpToCom, comToTcp).ConfigureAwait(false);
        sessionCts.Cancel();
        try { await finished.ConfigureAwait(false); } catch { /* session end */ }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Session error: {ex.Message}");
        logger.Error($"Bridge session error: {ex.Message}");
    }
    finally
    {
        try
        {
            if (port?.IsOpen == true) port.Close();
            port?.Dispose();
        }
        catch { /* ignore */ }
        Console.WriteLine("Client disconnected");
        logger.Info("Client disconnected");
    }
}

static bool TryParseEndpoint(string value, out IPAddress ip, out int port)
{
    ip = IPAddress.Any;
    port = 9100;
    var parts = value.Split(':');
    if (parts.Length != 2) return false;
    if (!int.TryParse(parts[1], out port)) return false;
    if (parts[0] is "*" or "0.0.0.0")
    {
        ip = IPAddress.Any;
        return true;
    }
    return IPAddress.TryParse(parts[0], out ip!);
}

static void PrintHelp()
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  PNC1050.TcpSerialBridge --listen 0.0.0.0:9100 --port COM5 [--baud 9600] [--flow Hardware]");
    Console.WriteLine();
    Console.WriteLine("On the plotting PC, set devices.json serial.transport = TcpRaw,");
    Console.WriteLine("tcpHost = <this machine>, tcpPort = 9100.");
    Console.WriteLine();
    Console.WriteLine("Available COM ports:");
    foreach (var p in SerialTransport.ListAvailablePorts())
        Console.WriteLine($"  {p}");
}
