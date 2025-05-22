using System.Windows;
using System.Windows.Controls;
using Serilog;

namespace ServerProject;

/// <summary>
/// Interaction logic for ServerPanel.xaml
/// </summary>
public partial class ServerPanel : UserControl
{
    private readonly ThreadPoolServer server = new ThreadPoolServer(2137, 10);
    private readonly ILogger log;

    public ServerPanel()
    {
        InitializeComponent();

        log = new LoggerConfiguration()
            .WriteTo.RichTextBox(LoggerBox)
            .WriteTo.Console()
            .CreateLogger();

        server.setLogger(log);

        log.Information("ServerPanel initialized");
    }

    private void StartServerButton_Click(object sender, RoutedEventArgs e)
    {
        log.Information("Server started");
        server.Start();
    }
}
