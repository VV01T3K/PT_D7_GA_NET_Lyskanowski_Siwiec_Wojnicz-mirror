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
            .WriteTo.RichTextBox(
                LoggerBox,
                outputTemplate: "{Timestamp:HH:mm:ss} [{Level}] {Message}{NewLine}"
            )
            .WriteTo.Console(
                outputTemplate: "{Timestamp:HH:mm:ss} [{Level}] {Message}{NewLine}{Exception}"
            )
            .CreateLogger();

        client = new Client().SetLogger(log);
    }

    private void LoggerBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        LoggerBox.ScrollToEnd();
    }

    public async void ConnectButton_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        button.IsEnabled = false;
        ConnectButton.IsEnabled = false;

        try
        {
            await client.SetHost(ServerIpTextBox.Text).SetPort(PortTextBox.Text).ConnectAsync();
        }
        finally
        {
            button.IsEnabled = !client.IsConnected();
        }

        UpdateUi();
    }

    public async void DisconnectButton_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        button.IsEnabled = false;
        PingButton.IsEnabled = false;

        try
        {
            await client.DisconnectAsync();
        }
        finally
        {
            UpdateUi();
        }
    }

    public async void PingButton_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        button.IsEnabled = false;

        try
        {
            await client.SendAsync(Message.Command.PING);
        }
        finally
        {
            UpdateUi();
        }
    }

    public void UpdateUi()
    {
        DisconnectButton.IsEnabled = client.IsConnected();
        PingButton.IsEnabled = client.IsConnected();
        ConnectButton.IsEnabled = !client.IsConnected();

        if (client.IsConnected())
        {
            StatusIndicator.Fill = System.Windows.Media.Brushes.Green;
            StatusText.Text = "Connected";
        }
        else
        {
            StatusIndicator.Fill = System.Windows.Media.Brushes.Red;
            StatusText.Text = "Disconnected";
        }
    }
}
