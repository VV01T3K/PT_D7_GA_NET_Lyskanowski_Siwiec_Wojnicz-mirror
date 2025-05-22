using System.Windows;
using System.Windows.Controls;
using Serilog;

namespace ServerProject;

/// <summary>
/// Interaction logic for ServerPanel.xaml
/// </summary>
public partial class ServerPanel : UserControl
{
    private readonly ConcurrentServer server = new ConcurrentServer("127.0.0.1", 2137, 5);
    private readonly ILogger log;

    public ServerPanel()
    {
        InitializeComponent();

        log = new LoggerConfiguration()
            .WriteTo.RichTextBox(
                LoggerBox,
                outputTemplate: "{Timestamp:HH:mm:ss} [{Level}] {Message}{NewLine}"
            )
            .WriteTo.Console(
                outputTemplate: "{Timestamp:HH:mm:ss} [{Level}] {Message}{NewLine}{Exception}"
            )
            .CreateLogger();

        log.Information("ServerPanel initialized");
    }

    private void LoggerBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        LoggerBox.ScrollToEnd();
    }

    private async void StartServerButton_Click(object sender, RoutedEventArgs e)
    {
        // Disable the start button while starting the server
        StartServerButton.IsEnabled = false;

        log.Information("Starting server...");
        await server.StartAsync();

        // Re-enable the stop button
        StartServerButton.IsEnabled = true;

        log.Information("Server started");
    }

    private void StopServerButton_Click(object sender, RoutedEventArgs e)
    {
        log.Information("Stopping server...");
        server.Stop();

        // Re-enable the start button
        StartServerButton.IsEnabled = true;

        log.Information("Server stopped");
    }
}
