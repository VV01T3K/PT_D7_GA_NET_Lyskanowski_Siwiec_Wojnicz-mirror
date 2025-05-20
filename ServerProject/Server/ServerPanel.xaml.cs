using System.Windows;
using System.Windows.Controls;

namespace ServerProject;

/// <summary>
/// Interaction logic for ServerPanel.xaml
/// </summary>
public partial class ServerPanel : UserControl
{
    private readonly ThreadPoolServer server = new ThreadPoolServer(2137, 10);

    public ServerPanel()
    {
        InitializeComponent();
    }

    private async void StartServerButton_Click(object sender, RoutedEventArgs e)
    {
        await server.StartAsync();
        MessageBox.Show("Server started!");
    }
}
