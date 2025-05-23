using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Serilog;

namespace ClientProject;

/// <summary>
/// Interaction logic for ServerPanel.xaml
/// </summary>
public partial class ServerPanel : UserControl
{
    private Server? server;
    private readonly ILogger log;
    private readonly ObservableCollection<string> activeClients =
        new ObservableCollection<string>();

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

        PortTextBox.Text = "2137";
        MaxConnectionsTextBox.Text = "5";

        ClientsListBox.ItemsSource = activeClients;

        StatusIndicator.Fill = Brushes.Red;
        StatusText.Text = "Stopped";

        StopServerButton.IsEnabled = false;
    }

    private void LoggerBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        LoggerBox.ScrollToEnd();
    }

    private async void StartServerButton_Click(object sender, RoutedEventArgs e)
    {
        // Validate inputs
        if (!int.TryParse(PortTextBox.Text, out int port))
        {
            MessageBox.Show(
                "Please enter a valid port number.",
                "Invalid Port",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
            return;
        }

        if (
            !int.TryParse(MaxConnectionsTextBox.Text, out int maxConnections)
            || maxConnections <= 0
        )
        {
            MessageBox.Show(
                "Please enter a valid number of maximum connections.",
                "Invalid Max Connections",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
            return;
        }

        var button = (Button)sender;
        button.IsEnabled = false;
        StartServerButton.IsEnabled = false;

        try
        {
            server = new Server(port, maxConnections, activeClients);
            server.SetLogger(log);

            StatusIndicator.Fill = Brushes.Green;
            StatusText.Text = $"Running on port {port}";
            StopServerButton.IsEnabled = true;

            await server.StartAsync();
        }
        catch (Exception ex)
        {
            log.Error(ex, "Failed to start server");
            UpdateServerStoppedUI();
        }
    }

    private void StopServerButton_Click(object sender, RoutedEventArgs e)
    {
        if (server != null)
        {
            server.Stop();
            UpdateServerStoppedUI();
            activeClients.Clear();
        }
    }

    private void UpdateServerStoppedUI()
    {
        this.StartServerButton.IsEnabled = true;
        StopServerButton.IsEnabled = false;
        StatusIndicator.Fill = Brushes.Red;
        StatusText.Text = "Stopped";
    }
}
