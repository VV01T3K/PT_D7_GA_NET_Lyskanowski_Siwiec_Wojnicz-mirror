using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using ClientProject.Comunication;
using ClientProject.ExampleObjects;
using Serilog;

namespace ClientProject;

/// <summary>
/// Interaction logic for ClientPanel.xaml
/// </summary>
public partial class ClientPanel : UserControl, INotifyPropertyChanged
{
    private Client client;
    private ILogger log;
    private bool isPingInProgress = false;
    private bool isRequestInProgress = false;

    private NumericObject _numericObject = new(1, 2, 3);

    public NumericObject NumObject
    {
        get => _numericObject;
        set
        {
            _numericObject = value;
            OnPropertyChanged();
        }
    }

    private int _selectedCommandIndex = 0;

    public int SelectedCommandIndex
    {
        get => _selectedCommandIndex;
        set
        {
            if (_selectedCommandIndex != value)
            {
                _selectedCommandIndex = value;
                OnPropertyChanged();
            }
        }
    }

    private string _fieldName = "";

    public string FieldName
    {
        get => _fieldName;
        set
        {
            if (_fieldName != value)
            {
                _fieldName = value;
                OnPropertyChanged();
            }
        }
    }

    public ObservableCollection<string> NumObjectProperties { get; } = new();

    private string _selectedFieldName = null!;

    public string SelectedFieldName
    {
        get => _selectedFieldName;
        set
        {
            if (_selectedFieldName != value)
            {
                _selectedFieldName = value;
                OnPropertyChanged();
            }
        }
    }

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

        client = new Client().SetLogger(log).SetConnectionClosedHandler(() => Dispatcher.Invoke(UpdateUi));

        foreach (
            var prop in typeof(NumericObject).GetProperties(
                BindingFlags.Public | BindingFlags.Instance
            )
        )
            NumObjectProperties.Add(prop.Name);
        SelectedFieldName = NumObjectProperties[0];

        DataContext = this;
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
            var clientName = ClientNameTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(clientName))
            {
                log.Error("Client name cannot be empty!");
                return;
            }

            client.SetClientName(clientName);

            await client.SetHost(ServerIpTextBox.Text).SetPort(PortTextBox.Text).ConnectAsync();
        }
        finally
        {
            button.IsEnabled = !client.IsConnected();
        }

        UpdateUi();
    }

    public void DisconnectButton_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        button.IsEnabled = false;
        PingButton.IsEnabled = false;

        try
        {
            client.Disconnect();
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
        RequestCommandButton.IsEnabled = false;
        isPingInProgress = true;

        try
        {
            await client.SendAsync(Message.Command.PING);
        }
        finally
        {
            isPingInProgress = false;
            UpdateUi();
        }
    }

    private async void RequestCommandButton_Click(object sender, RoutedEventArgs e)
    {
        log.Information(
            "RequestCommandButton_Click: SelectedFieldName: {SelectedFieldName}, SelectedCommandIndex: {SelectedCommandIndex}",
            SelectedFieldName,
            SelectedCommandIndex
        );

        var button = (Button)sender;
        button.IsEnabled = false;
        PingButton.IsEnabled = false;
        isRequestInProgress = true;

        try
        {
            var msg = new Message(
                SelectedCommandIndex == 0 ? Message.Command.INCREMENT : Message.Command.DECREMENT,
                new Tuple<NumericObject, string>(NumObject, SelectedFieldName)
            );

            var response = await client.SendAsync(msg);

            if (response is not Response.OK)
            {
                log.Error("Error sending command: {Response}", response);
                return;
            }

            var message = await client.AwaitMessageAsync();

            if (
                message is not Message
                || message.CommandType is not Message.Command.SHOW_DIFF
                || message.Payload is not NumericObject payload
            )
            {
                await client.SendAsync(Response.ERROR);
                return;
            }

            await client.SendAsync(Response.OK);

            var strDiff = NumObject.GetDiff(payload);
            NumObject = payload;

            log.Information("Diff: {Diff}", strDiff);
        }
        finally
        {
            isRequestInProgress = false;
            UpdateUi();
        }
    }

    public void UpdateUi()
    {
        var isConnected = client.IsConnected();
        DisconnectButton.IsEnabled = isConnected;
        PingButton.IsEnabled = isConnected && !isRequestInProgress;
        RequestCommandButton.IsEnabled = isConnected && !isPingInProgress && !isRequestInProgress;
        ConnectButton.IsEnabled = !isConnected;

        if (isConnected)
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

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string propertyName = null!)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}