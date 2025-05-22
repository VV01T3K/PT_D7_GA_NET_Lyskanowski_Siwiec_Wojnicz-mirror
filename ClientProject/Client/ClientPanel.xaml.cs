using System.Windows;
using System.Windows.Controls;
using Serilog;

namespace ClientProject;

/// <summary>
/// Interaction logic for ClientPanel.xaml
/// </summary>
public partial class ClientPanel : UserControl
{
    private Client client;
    private ILogger log;

    public ClientPanel()
    {
        InitializeComponent();

        log = new LoggerConfiguration()
            .WriteTo.RichTextBox(LoggerBox)
            .WriteTo.Console()
            .CreateLogger();

        client = new Client().SetLogger(log);
    }

    private void LoggerBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        LoggerBox.ScrollToEnd();
    }

    public void ConnectButton_Click(object sender, RoutedEventArgs e)
    {
        client.SetHost(ServerIpTextBox.Text).SetPort(PortTextBox.Text).Connect();
    }

    public void SendButton_Click(object sender, RoutedEventArgs e)
    {
        client.Send(Message.Command.PING);
    }

    public void DisconnectButton_Click(object sender, RoutedEventArgs e)
    {
        client.Disconnect();
    }

    public void PingButton_Click(object sender, RoutedEventArgs e)
    {
        client.Send(Message.Command.PING);
    }
}
