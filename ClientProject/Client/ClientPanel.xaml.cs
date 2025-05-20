using System.Windows;
using System.Windows.Controls;

namespace ClientProject;

/// <summary>
/// Interaction logic for ClientPanel.xaml
/// </summary>
public partial class ClientPanel : UserControl
{
    public ClientPanel()
    {
        InitializeComponent();
    }

    public async void ConnectButton_Click(object sender, RoutedEventArgs e)
    {
        SimpleClient client = new SimpleClient("127.0.0.1", 2137);
        string message = "Hello, Server!";
        await client.ConnectAndSendAsync(message);
        MessageBox.Show("Message sent!");
    }
}
