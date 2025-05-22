using System.Windows;
using System.Windows.Controls;
using Serilog;
using ServerProject.Communication;

namespace ClientProject;

/// <summary>
/// Interaction logic for ClientPanel.xaml
/// </summary>
public partial class ClientPanel : UserControl
{
    private Client client;

    public ClientPanel()
    {
        InitializeComponent();
    }

    public void ConnectButton_Click(object sender, RoutedEventArgs e)
    {
        client = new Client(
            "localhost",
            2137,
            new LoggerConfiguration().WriteTo.Console().CreateLogger()
        );
    }

    public void SendButton_Click(object sender, RoutedEventArgs e)
    {
        if (client.IsConnected)
        {
            var res = client.Send(new Message(Message.Command.PING));
            MessageBox.Show($"Response: {res}");
        }
        else
        {
            MessageBox.Show("Client is not connected.");
        }
    }
}
