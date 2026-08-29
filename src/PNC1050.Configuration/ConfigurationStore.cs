namespace PNC1050.Configuration;

using System.Text.Json;
using System.Text.Json.Serialization;
using PNC1050.Core;

public sealed class DriverConfiguration
{
    public string ActiveDeviceId { get; set; } = "";
    public List<DeviceProfile> Devices { get; set; } = new();
    public string LogDirectory { get; set; } = GetDefaultLogDirectory();
    public string SpoolDirectory { get; set; } = GetDefaultSpoolDirectory();

    public DeviceProfile? GetActiveDevice() =>
        Devices.FirstOrDefault(d => d.Id == ActiveDeviceId) ?? Devices.FirstOrDefault();

    public static string GetDefaultConfigPath()
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "PNC1050");
        Directory.CreateDirectory(root);
        return Path.Combine(root, "devices.json");
    }

    public static string GetDefaultLogDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "PNC1050", "logs");

    public static string GetDefaultSpoolDirectory() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "PNC1050", "spool");
}

public sealed class ConfigurationStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public string ConfigPath { get; }

    public ConfigurationStore(string? configPath = null)
    {
        ConfigPath = configPath ?? DriverConfiguration.GetDefaultConfigPath();
    }

    public DriverConfiguration Load()
    {
        if (!File.Exists(ConfigPath))
        {
            var created = CreateDefault();
            Save(created);
            return created;
        }

        var json = File.ReadAllText(ConfigPath);
        return JsonSerializer.Deserialize<DriverConfiguration>(json, JsonOptions)
               ?? CreateDefault();
    }

    public void Save(DriverConfiguration config)
    {
        var dir = Path.GetDirectoryName(ConfigPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(ConfigPath, json);
    }

    public static DriverConfiguration CreateDefault()
    {
        var device = new DeviceProfile
        {
            DisplayName = "PNC-1050",
            Serial = new Serial.SerialSettings
            {
                PortName = "", // never hard-code COM5
                BaudRate = DeviceConstants.DefaultBaudRate
            }
        };
        return new DriverConfiguration
        {
            ActiveDeviceId = device.Id,
            Devices = new List<DeviceProfile> { device }
        };
    }
}
