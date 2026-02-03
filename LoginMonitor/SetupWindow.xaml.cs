using System.Windows;
using System.Windows.Forms;
using System.IO;
using Microsoft.Win32;

namespace LoginMonitor;

/// <summary>
/// Setup window for configuring Login Monitor application.
/// </summary>
public partial class SetupWindow : Window
{
    public string SelectedPhotoPath { get; private set; } = @"C:\ProgramData\LoginMonitor\Photos\";
    public bool CreateShortcut { get; private set; } = true;
    public bool RunOnStartup { get; private set; } = true;

    public SetupWindow()
    {
        InitializeComponent();
        PhotoPathTextBox.Text = SelectedPhotoPath;
    }

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new FolderBrowserDialog
        {
            Description = "Select folder to store login photos",
            SelectedPath = SelectedPhotoPath
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            SelectedPhotoPath = dialog.SelectedPath;
            PhotoPathTextBox.Text = SelectedPhotoPath;
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void FinishButton_Click(object sender, RoutedEventArgs e)
    {
        CreateShortcut = CreateShortcutCheckBox.IsChecked ?? false;
        RunOnStartup = RunOnStartupCheckBox.IsChecked ?? false;

        // Validate photo path
        if (!Directory.Exists(SelectedPhotoPath))
        {
            try
            {
                Directory.CreateDirectory(SelectedPhotoPath);
            }
            catch
            {
                System.Windows.MessageBox.Show("Cannot create the selected photo directory. Please choose a different location.",
                    "Invalid Path", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
        }

        // Create desktop shortcut if requested
        if (CreateShortcut)
        {
            CreateDesktopShortcut();
        }

        // Configure startup if requested
        if (RunOnStartup)
        {
            ConfigureStartup();
        }

        // Save settings
        SaveSettings();

        DialogResult = true;
        Close();
    }

    private void CreateDesktopShortcut()
    {
        try
        {
            string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string shortcutPath = Path.Combine(desktopPath, "Login Monitor.lnk");

            // Create shortcut using Windows Script Host
            var shell = new IWshRuntimeLibrary.WshShell();
            var shortcut = (IWshRuntimeLibrary.IWshShortcut)shell.CreateShortcut(shortcutPath);
            shortcut.Description = "Login Monitor Security Application";
            shortcut.TargetPath = exePath;
            shortcut.WorkingDirectory = Path.GetDirectoryName(exePath);
            shortcut.Save();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Failed to create desktop shortcut: {ex.Message}",
                "Shortcut Creation Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ConfigureStartup()
    {
        try
        {
            string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            using var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
            key?.SetValue("LoginMonitor", $"\"{exePath}\"");
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Failed to configure startup: {ex.Message}",
                "Startup Configuration Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void SaveSettings()
    {
        try
        {
            var settings = new
            {
                PhotoPath = SelectedPhotoPath,
                CreateShortcut = CreateShortcut,
                RunOnStartup = RunOnStartup
            };

            string settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LoginMonitor", "settings.json");
            Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
            File.WriteAllText(settingsPath, System.Text.Json.JsonSerializer.Serialize(settings));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to save settings: {ex.Message}");
        }
    }
}
