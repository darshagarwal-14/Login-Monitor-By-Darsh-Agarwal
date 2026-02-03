using System.Windows;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;

namespace LoginMonitor;

/// <summary>
/// Main window for the Login Monitor tray application.
/// Runs hidden and provides tray icon for monitoring.
/// </summary>
public partial class MainWindow : Window
{
    private NotifyIcon? _notifyIcon;
    private EventMonitor? _eventMonitor;
    private CameraCapture? _cameraCapture;
    private DataStorage? _dataStorage;

    public MainWindow()
    {
        // Check if running as administrator
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var principal = new System.Security.Principal.WindowsPrincipal(identity);
        bool isAdmin = principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

        if (!isAdmin)
        {
            ShowNotification("Administrator Required", "Please run this application as administrator to monitor login events.");
        }

        // Initialize components
        _dataStorage = new DataStorage();
        _dataStorage.Initialize();

        _cameraCapture = new CameraCapture();
        var cameraInitialized = Task.Run(() => _cameraCapture.InitializeAsync()).Result;

        if (!cameraInitialized)
        {
            ShowNotification("Camera Error", "Camera initialization failed. Photos will not be captured.");
        }

        _eventMonitor = new EventMonitor();
        _eventMonitor.LoginEventDetected += OnLoginEventDetected;

        // Setup tray icon
        SetupTrayIcon();

        // Start monitoring
        _eventMonitor.StartMonitoring();

        string statusMessage = "Application started";
        if (isAdmin)
        {
            statusMessage += " and monitoring login events.";
        }
        else
        {
            statusMessage += ". Run as administrator for full functionality.";
        }

        ShowNotification("Login Monitor", statusMessage);
    }

    /// <summary>
    /// Sets up the system tray icon.
    /// </summary>
    private void SetupTrayIcon()
    {
        _notifyIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application, // Default icon, can be customized
            Text = "Login Monitor",
            Visible = true
        };

        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add("Exit", null, OnExitClicked);
        _notifyIcon.ContextMenuStrip = contextMenu;
    }

    /// <summary>
    /// Handles login event detection.
    /// Captures photo and logs the event.
    /// </summary>
    private async void OnLoginEventDetected(object? sender, LoginEventArgs e)
    {
        try
        {
            string photoFilename = string.Empty;
            string message;

            if (e.EventType == "FailedLogon")
            {
                message = $"Failed login attempt detected for user '{e.Username ?? "Unknown"}'";
            }
            else
            {
                message = $"{e.EventType} detected";
                if (e.FailedAttemptsBefore.Count > 0)
                {
                    message += $" after {e.FailedAttemptsBefore.Count} failed attempts";
                }
            }

            if (_cameraCapture != null)
            {
                var filename = _dataStorage!.GeneratePhotoFilename(e.Timestamp, e.EventType);
                var photoPath = _dataStorage.GetPhotoPath(filename);

                var captureSuccess = await _cameraCapture.CapturePhotoAsync(photoPath);
                if (captureSuccess)
                {
                    photoFilename = filename;
                    message += ". Photo captured successfully.";
                }
                else
                {
                    message += ". Photo capture failed.";
                }
            }
            else
            {
                message += ". Camera not available.";
            }

            // Log the event
            _dataStorage!.LogEvent(e, photoFilename);

            // Show notification
            ShowNotification("Login Event", message);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error handling login event: {ex.Message}");
            ShowNotification("Login Monitor Error", $"Error processing login event: {ex.Message}");
        }
    }

    /// <summary>
    /// Handles exit menu item click.
    /// </summary>
    private void OnExitClicked(object? sender, EventArgs e)
    {
        _eventMonitor?.StopMonitoring();
        _cameraCapture?.Dispose();
        _notifyIcon?.Dispose();
        System.Windows.Application.Current.Shutdown();
    }

    /// <summary>
    /// Shows a system tray notification.
    /// </summary>
    private void ShowNotification(string title, string message)
    {
        if (_notifyIcon != null)
        {
            _notifyIcon.ShowBalloonTip(3000, title, message, ToolTipIcon.Info);
        }
    }

    /// <summary>
    /// Overrides window closing to hide instead of close.
    /// </summary>
    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
    }
}
