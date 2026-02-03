using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Collections.Generic;

namespace LoginMonitor;

/// <summary>
/// Monitors Windows Security Event Log for login events.
/// </summary>
public class EventMonitor
{
    private EventLogWatcher? _watcher;
    private readonly List<FailedLoginAttempt> _failedAttempts = new();

    public event EventHandler<LoginEventArgs>? LoginEventDetected;

    /// <summary>
    /// Starts monitoring the Security event log for specified event IDs.
    /// Requires administrative privileges.
    /// </summary>
    public void StartMonitoring()
    {
        try
        {
            // Check if running as administrator
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            bool isAdmin = principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

            if (!isAdmin)
            {
                Debug.WriteLine("WARNING: Application is not running as administrator. Security event log access will fail.");
            }

            // Query for Event IDs: 4625 (failed logon), 4624 (successful logon), 4801 (workstation unlocked)
            string query = @"<QueryList>
                <Query Id='0' Path='Security'>
                    <Select Path='Security'>*[System[(EventID=4625 or EventID=4624 or EventID=4801)]]</Select>
                </Query>
            </QueryList>";

            var eventQuery = new EventLogQuery("Security", PathType.LogName, query);
            _watcher = new EventLogWatcher(eventQuery);

            _watcher.EventRecordWritten += OnEventRecordWritten;
            _watcher.Enabled = true;

            Debug.WriteLine("Event monitoring started successfully.");
        }
        catch (Exception ex)
        {
            // Log error - in production, use proper logging
            Debug.WriteLine($"Failed to start event monitoring: {ex.Message}");
        }
    }

    /// <summary>
    /// Stops monitoring.
    /// </summary>
    public void StopMonitoring()
    {
        if (_watcher != null)
        {
            _watcher.Enabled = false;
            _watcher.EventRecordWritten -= OnEventRecordWritten;
            _watcher.Dispose();
            _watcher = null;
        }
    }

    private void OnEventRecordWritten(object? sender, EventRecordWrittenEventArgs e)
    {
        if (e.EventRecord == null) return;

        var eventId = e.EventRecord.Id;
        var timestamp = e.EventRecord.TimeCreated ?? DateTime.Now;
        string? username = ExtractUsername(e.EventRecord);

        switch (eventId)
        {
            case 4625: // Failed logon
                var failedAttempt = new FailedLoginAttempt
                {
                    Timestamp = timestamp,
                    Username = username
                };
                _failedAttempts.Add(failedAttempt);

                // Fire event for failed login attempt
                LoginEventDetected?.Invoke(this, new LoginEventArgs
                {
                    EventType = "FailedLogon",
                    Timestamp = timestamp,
                    Username = username,
                    FailedAttemptsBefore = new List<FailedLoginAttempt> { failedAttempt }
                });
                break;

            case 4624: // Successful logon
            case 4801: // Workstation unlocked
                var eventType = eventId == 4624 ? "SuccessfulLogon" : "WorkstationUnlocked";
                LoginEventDetected?.Invoke(this, new LoginEventArgs
                {
                    EventType = eventType,
                    Timestamp = timestamp,
                    Username = username,
                    FailedAttemptsBefore = _failedAttempts.ToList()
                });
                _failedAttempts.Clear(); // Clear after successful login
                break;
        }
    }

    private string? ExtractUsername(EventRecord record)
    {
        try
        {
            // Extract username from event properties
            // For EventID 4624/4625, username is in property 5 (TargetUserName)
            // For EventID 4801, it might be different
            var properties = record.Properties;
            if (properties.Count > 5)
            {
                return properties[5].Value?.ToString();
            }
        }
        catch
        {
            // Ignore extraction errors
        }
        return null;
    }
}

public class FailedLoginAttempt
{
    public DateTime Timestamp { get; set; }
    public string? Username { get; set; }
}

public class LoginEventArgs : EventArgs
{
    public string EventType { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string? Username { get; set; }
    public List<FailedLoginAttempt> FailedAttemptsBefore { get; set; } = new();
}
