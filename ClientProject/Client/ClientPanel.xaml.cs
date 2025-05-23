using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;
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

    private NumericObject _numericObject = new NumericObject(1, 2, 3);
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

    private string _selectedFieldName;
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

        client = new Client().SetLogger(log);

        // Populate NumObjectProperties with property names of NumObject
        foreach (
            var prop in typeof(NumericObject).GetProperties(
                BindingFlags.Public | BindingFlags.Instance
            )
        )
        {
            NumObjectProperties.Add(prop.Name);
        }
        SelectedFieldName = NumObjectProperties.Count > 0 ? NumObjectProperties[0] : null;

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

        try
        {
            await client.SendAsync(Message.Command.PING);
        }
        finally
        {
            UpdateUi();
        }
    }

    private async void SendCommandButton_Click(object sender, RoutedEventArgs e)
    {
        log.Information(
            "SendCommandButton_Click: SelectedFieldName: {SelectedFieldName}, SelectedCommandIndex: {SelectedCommandIndex}",
            SelectedFieldName,
            SelectedCommandIndex
        );
        if (string.IsNullOrEmpty(SelectedFieldName))
            return;

        var prop = typeof(NumericObject).GetProperty(SelectedFieldName);
        if (prop == null || !prop.CanRead || !prop.CanWrite)
            return;

        var msg = new Message(
            SelectedCommandIndex == 0 ? Message.Command.INCREMENT : Message.Command.DECREMENT,
            new IncDecPayload(SelectedFieldName, NumObject)
        );
        await client.SendAsync(msg);

        var response = await client.AwaitMessageAsync();
        if (response == null)
            return;
        if (response.CommandType == Message.Command.SHOW_DIFF)
        {
            NumericObject? diff = null;

            if (response.Payload is NumericObject directPayload)
            {
                diff = directPayload;
            }
            else if (response.Payload is JsonElement jsonElement)
            {
                // Convert JsonElement to NumericObject
                diff = JsonSerializer.Deserialize<NumericObject>(
                    JsonSerializer.Serialize(jsonElement),
                    NetworkStreamAdapter.JsonOptions
                );
            }
            else
            {
                log.Error("Unexpected payload type: {PayloadType}", response.Payload?.GetType());
                return;
            }

            if (diff != null)
            {
                var strDiff = NumObject.GetDiff(diff);
                log.Information("Diff: {Diff}", strDiff);
                MessageBox.Show(strDiff, "Diff", MessageBoxButton.OK, MessageBoxImage.Information);
                NumObject = diff;
                log.Information("NumObject updated");
            }
        }
        else
        {
            log.Error("Unexpected response type: {Response}", response?.GetType());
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

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string propertyName = null!)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
