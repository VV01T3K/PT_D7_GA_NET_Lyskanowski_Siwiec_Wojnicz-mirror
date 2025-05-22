using System.Windows;
using System.Windows.Controls;
using Serilog;

namespace ServerProject;

/// <summary>
/// Interaction logic for ServerPanel.xaml
/// </summary>
public partial class ServerPanel : UserControl
{
    private readonly ConcurrentServer server = new ConcurrentServer(2137, 5);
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

        server.SetLogger(log);
    }

    private void LoggerBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        LoggerBox.ScrollToEnd();
    }

    private async void StartServerButton_Click(object sender, RoutedEventArgs e)
    {
        StartServerButton.IsEnabled = false;
        await server.StartAsync();
        StartServerButton.IsEnabled = true;
    }

    private void StopServerButton_Click(object sender, RoutedEventArgs e)
    {
        server.Stop();
        StartServerButton.IsEnabled = true;
    }
}
