using System.Windows;

namespace LoginMonitor;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Create and show the main window (which will be hidden)
        var mainWindow = new MainWindow();
        mainWindow.Show();
    }
}

