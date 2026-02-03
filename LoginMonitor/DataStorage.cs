using System.Text.Json;
using System.IO;

namespace LoginMonitor;

/// <summary>
/// Handles data storage for photos and logs.
/// </summary>
public class DataStorage
{
    private const string PhotosDirectory = @"C:\ProgramData\LoginMonitor\Photos";
    private const string LogFilePath = @"C:\ProgramData\LoginMonitor\log.json";

    /// <summary>
    /// Initializes storage directories.
    /// </summary>
    public void Initialize()
    {
        try
        {
            Directory.CreateDirectory(PhotosDirectory);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to create photos directory: {ex.Message}");
        }
    }

    /// <summary>
    /// Generates filename for photo based on timestamp and event type.
    /// </summary>
    public string GeneratePhotoFilename(DateTime timestamp, string eventType)
    {
        return $"{timestamp:yyyy-MM-dd_HH-mm-ss}_{eventType}.jpg";
    }

    /// <summary>
    /// Gets full path for photo file.
    /// </summary>
    public string GetPhotoPath(string filename)
    {
        return Path.Combine(PhotosDirectory, filename);
    }

    /// <summary>
    /// Logs event data to JSON file.
    /// </summary>
    public void LogEvent(LoginEventArgs eventArgs, string photoFilename)
    {
        try
        {
            var logEntry = new LogEntry
            {
                Timestamp = eventArgs.Timestamp,
                EventId = GetEventIdFromType(eventArgs.EventType),
                Username = eventArgs.Username,
                PhotoFilename = photoFilename,
                FailedAttemptsBefore = eventArgs.FailedAttemptsBefore.Count
            };

            var logEntries = LoadLogEntries();
            logEntries.Add(logEntry);

            var json = JsonSerializer.Serialize(logEntries, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(LogFilePath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to log event: {ex.Message}");
        }
    }

    private int GetEventIdFromType(string eventType)
    {
        return eventType switch
        {
            "SuccessfulLogon" => 4624,
            "WorkstationUnlocked" => 4801,
            _ => 0
        };
    }

    private List<LogEntry> LoadLogEntries()
    {
        try
        {
            if (File.Exists(LogFilePath))
            {
                var json = File.ReadAllText(LogFilePath);
                return JsonSerializer.Deserialize<List<LogEntry>>(json) ?? new List<LogEntry>();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load log entries: {ex.Message}");
        }
        return new List<LogEntry>();
    }
}

public class LogEntry
{
    public DateTime Timestamp { get; set; }
    public int EventId { get; set; }
    public string? Username { get; set; }
    public string PhotoFilename { get; set; } = string.Empty;
    public int FailedAttemptsBefore { get; set; }
}
