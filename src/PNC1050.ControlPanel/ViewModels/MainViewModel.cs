using System;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PNC1050.Calibration;
using PNC1050.Configuration;
using PNC1050.Core;
using PNC1050.Diagnostics;
using PNC1050.Logging;
using PNC1050.Pens;
using PNC1050.PlotQueue;
using PNC1050.Serial;

namespace PNC1050.ControlPanel.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly ConfigurationStore _store;
    private readonly PlotLogger _logger;
    private readonly PlotQueueService _queue;
    private readonly DiagnosticsService _diagnostics;
    private DriverConfiguration _config;

    public MainViewModel()
    {
        _store = new ConfigurationStore();
        _config = _store.Load();
        DirectoryEnsure();
        _logger = new PlotLogger(_config.LogDirectory);
        _queue = new PlotQueueService(_logger);
        _diagnostics = new DiagnosticsService(_logger);
        _queue.JobChanged += job => Avalonia.Threading.Dispatcher.UIThread.Post(() => UpsertJob(job));

        Devices = new ObservableCollection<DeviceProfile>(_config.Devices);
        QueueJobs = new ObservableCollection<PlotJob>();
        LogLines = new ObservableCollection<string>();
        AvailablePorts = new ObservableCollection<string>(SerialTransport.ListAvailablePorts());
        PenSortModes = Enum.GetValues<PenSortMode>();
        FlowModes = Enum.GetValues<FlowControlMode>();
        TransportModes = Enum.GetValues<TransportMode>();

        ActiveDevice = _config.GetActiveDevice();
        StatusText = "Ready.";
        CaptionText = "PNC-1050 Control Panel";
        LedColor = "#00FF00";
        TickClock();
        _ = BlinkLedAsync();
    }

    public ObservableCollection<DeviceProfile> Devices { get; }
    public ObservableCollection<PlotJob> QueueJobs { get; }
    public ObservableCollection<string> LogLines { get; }
    public ObservableCollection<string> AvailablePorts { get; }
    public PenSortMode[] PenSortModes { get; }
    public FlowControlMode[] FlowModes { get; }
    public TransportMode[] TransportModes { get; }

    [ObservableProperty] private DeviceProfile? _activeDevice;
    [ObservableProperty] private string _statusText = "";
    [ObservableProperty] private string _captionText = "";
    [ObservableProperty] private string _clockText = "";
    [ObservableProperty] private string _ledColor = "#00FF00";
    [ObservableProperty] private string _connectionResult = "";
    [ObservableProperty] private string _diagnosticsReport = "";
    [ObservableProperty] private string _calibrationMeasuredX = "100";
    [ObservableProperty] private string _calibrationMeasuredY = "100";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private int _selectedTabIndex;

    partial void OnActiveDeviceChanged(DeviceProfile? value)
    {
        if (value is null) return;
        _config.ActiveDeviceId = value.Id;
        CaptionText = $"{value.DisplayName} - PNC-1050 Control Panel";
        StatusText = $"Active device: {value.DisplayName}";
    }

    [RelayCommand]
    private void RefreshPorts()
    {
        AvailablePorts.Clear();
        foreach (var p in SerialTransport.ListAvailablePorts())
            AvailablePorts.Add(p);
        StatusText = AvailablePorts.Count == 0
            ? "No COM ports detected. Connect USB-to-RS-232C adapter."
            : $"Found {AvailablePorts.Count} COM port(s).";
        AppendLog(StatusText);
    }

    [RelayCommand]
    private void Save()
    {
        if (ActiveDevice is not null && !Devices.Contains(ActiveDevice))
            Devices.Add(ActiveDevice);
        _config.Devices = Devices.ToList();
        if (ActiveDevice is not null)
            _config.ActiveDeviceId = ActiveDevice.Id;
        _store.Save(_config);
        StatusText = $"Saved configuration → {_store.ConfigPath}";
        AppendLog(StatusText);
        FlashLed("#FFFF00");
    }

    [RelayCommand]
    private void AddDevice()
    {
        var d = new DeviceProfile { DisplayName = $"PNC-1050 - Machine {Devices.Count + 1}" };
        Devices.Add(d);
        ActiveDevice = d;
        StatusText = "Device added.";
    }

    [RelayCommand]
    private async Task TestConnectionAsync()
    {
        if (ActiveDevice is null) return;
        IsBusy = true;
        FlashLed("#FFFF00");
        StatusText = "Testing connection…";
        try
        {
            using var transport = TransportFactory.Create(ActiveDevice.Serial, _logger);
            ConnectionResult = await transport.TestConnectionAsync();
            StatusText = ConnectionResult;
            AppendLog(ConnectionResult);
            FlashLed("#00FF00");
        }
        catch (Exception ex)
        {
            ConnectionResult = ex is PlotException pe ? pe.ToUserMessage() : ex.Message;
            StatusText = "Connection test failed.";
            AppendLog(ConnectionResult);
            FlashLed("#FF0000");
        }
        finally
        {
            IsBusy = false;
            RefreshDiagnostics();
        }
    }

    [RelayCommand]
    private void ApplyCalibration()
    {
        if (ActiveDevice is null) return;
        if (!double.TryParse(CalibrationMeasuredX, out var mx) ||
            !double.TryParse(CalibrationMeasuredY, out var my))
        {
            StatusText = "Enter numeric measured X/Y distances.";
            return;
        }

        ActiveDevice.Calibration = CalibrationCalculator.FromMeasured(
            CalibrationPattern.HorizontalLineMm,
            CalibrationPattern.VerticalLineMm,
            mx, my,
            ActiveDevice.Calibration);
        StatusText =
            $"Calibration updated: scale_x={ActiveDevice.Calibration.ScaleX:F6} scale_y={ActiveDevice.Calibration.ScaleY:F6}";
        AppendLog(StatusText);
        Save();
    }

    [RelayCommand]
    private void GenerateCalibrationPattern()
    {
        if (ActiveDevice is null) return;
        var pattern = CalibrationPattern.Create();
        var converter = new CammGl3.GeometryToMachine();
        var encoder = new CammGl3.CammGl3Encoder();
        encoder.Encode(converter.Convert(pattern));
        var path = Path.Combine(_config.SpoolDirectory, "PNC1050_CALIBRATION.camm");
        Directory.CreateDirectory(_config.SpoolDirectory);
        File.WriteAllText(path, encoder.GetEncodedStream());
        StatusText = $"Wrote calibration pattern: {path}";
        AppendLog(StatusText);

        // Demo queue entry
        var job = _queue.Enqueue(new PlotJob
        {
            FileName = "PNC1050_CALIBRATION.camm",
            PaperSize = "Custom",
            Scale = "1:1",
            VectorCount = pattern.EstimateVectorCount(),
            EstimatedPlotBytes = encoder.GetEncodedStream().Length,
            DeviceProfileId = ActiveDevice.Id,
            Status = PlotJobStatus.Completed
        });
        UpsertJob(job);
    }

    [RelayCommand]
    private void RefreshDiagnostics()
    {
        if (ActiveDevice is null) return;
        using var t = new NullSerialTransport(ActiveDevice.Serial, _logger);
        var snap = _diagnostics.Capture(t, IsBusy ? "Busy" : "Idle", null);
        DiagnosticsReport = _diagnostics.FormatReport(snap);
        foreach (var line in _logger.GetEntries().TakeLast(20))
        {
            if (!LogLines.Contains(line))
                LogLines.Add(line);
        }
    }

    [RelayCommand]
    private void ClearQueue()
    {
        QueueJobs.Clear();
        StatusText = "Queue view cleared.";
    }

    [RelayCommand]
    private void SimulateQueuedJob()
    {
        if (ActiveDevice is null) return;
        var job = _queue.Enqueue(new PlotJob
        {
            FileName = "DEMO_LAYOUT.plt",
            LayoutName = "Layout1",
            PaperSize = "11x17",
            Scale = "1:50",
            VectorCount = 128,
            EstimatedPlotBytes = 4096,
            DeviceProfileId = ActiveDevice.Id
        });
        UpsertJob(job);
        StatusText = $"Queued demo job {job.Id.ToString()[..8]}…";
        _ = AnimateJobAsync(job.Id);
    }

    private async Task AnimateJobAsync(Guid id)
    {
        foreach (var st in new[]
                 {
                     PlotJobStatus.Preparing, PlotJobStatus.Converting,
                     PlotJobStatus.Transmitting, PlotJobStatus.Completed
                 })
        {
            await Task.Delay(500);
            _queue.UpdateStatus(id, st);
            FlashLed(st == PlotJobStatus.Completed ? "#00FF00" : "#FFFF00");
        }
    }

    private void UpsertJob(PlotJob job)
    {
        var existing = QueueJobs.FirstOrDefault(j => j.Id == job.Id);
        if (existing is null)
            QueueJobs.Insert(0, job);
        else
        {
            var idx = QueueJobs.IndexOf(existing);
            QueueJobs[idx] = job;
        }
    }

    private void AppendLog(string line)
    {
        var stamped = $"[{DateTime.Now:HH:mm:ss}] {line}";
        LogLines.Add(stamped);
        _logger.Info(line);
    }

    private void DirectoryEnsure()
    {
        Directory.CreateDirectory(_config.LogDirectory);
        Directory.CreateDirectory(_config.SpoolDirectory);
    }

    private async void TickClock()
    {
        while (true)
        {
            ClockText = DateTime.Now.ToString("HH:mm:ss");
            await Task.Delay(1000);
        }
    }

    private async Task BlinkLedAsync()
    {
        while (true)
        {
            if (!IsBusy)
            {
                LedColor = "#00FF00";
                await Task.Delay(800);
                LedColor = "#008000";
                await Task.Delay(800);
            }
            else
            {
                await Task.Delay(200);
            }
        }
    }

    private async void FlashLed(string color)
    {
        LedColor = color;
        await Task.Delay(400);
    }
}
