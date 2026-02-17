using System.Text.Json;
using SyncWorker.Interfaces;

namespace SyncWorker.Services;

public class WatermarkService : IWatermarkService
{
    private readonly string _filePath;
    private Dictionary<string, DateTime> _watermarks = new();
    private readonly object _lock = new();

    public WatermarkService()
    {
        if (Directory.Exists("/data"))
        {
            // We are likely in Docker (or a Linux machine with this folder)
            _filePath = "/data/watermarks.json";
        }
        else
        {
            // We are likely on Local Windows
            // We save it in the AppData folder so it survives Clean/Rebuilds of Visual Studio
            var localFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TccSyncWorker");
            _filePath = Path.Combine(localFolder, "watermarks.json");
        }

        EnsureFileExists();
        LoadWatermarks();
    }

    private void EnsureFileExists()
    {
        lock (_lock)
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Console.WriteLine($"Creating directory: {directory}");
                Directory.CreateDirectory(directory);
            }

            if (!File.Exists(_filePath))
            {
                Console.WriteLine($"Creating empty watermark file: {_filePath}");
                File.WriteAllText(_filePath, "{}");
            }
        }
    }

    private void LoadWatermarks()
    {
        lock (_lock)
        {
            var json = File.ReadAllText(_filePath);

            // Case-insensitive deserialization is safer
            _watermarks = JsonSerializer.Deserialize<Dictionary<string, DateTime>>(json)
                          ?? new Dictionary<string, DateTime>();

            Console.WriteLine($"Watermarks loaded from: {_filePath}");
        }
    }

    public DateTime GetWatermark(string jobName)
    {
        lock (_lock)
        {
            // Default to 24 hours ago if key doesn't exist
            return _watermarks.ContainsKey(jobName) ? _watermarks[jobName] : DateTime.UtcNow.AddDays(-1);
        }
    }

    public void SaveWatermark(string jobName, DateTime date)
    {
        lock (_lock)
        {
            _watermarks[jobName] = date;

            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(_watermarks, options);

            File.WriteAllText(_filePath, json);
        }
    }
}