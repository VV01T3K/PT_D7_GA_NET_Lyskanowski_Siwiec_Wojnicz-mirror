using System.Reflection;
using System.Windows;

namespace GUI_Application.UI;

/// <summary>
/// Interaction logic for VersionWindow.xaml
/// </summary>
public partial class VersionWindow : Window
{
    public VersionWindow()
    {
        InitializeComponent();
        LoadVersionInfo();
    }

    public static void OpenModal()
    {
        var versionWindow = new VersionWindow();
        versionWindow.Owner = Application.Current.MainWindow;
        versionWindow.ShowDialog();
    }

    private void LoadVersionInfo()
    {
        Version? version = Assembly.GetExecutingAssembly().GetName().Version;
        this.VersionText.Text =
            version != null
                ? $"Version: {version.Major}.{version.Minor}.{version.Build}"
                : "Version: Unknown";

        this.BuildDateText.Text = $"Build date: April 27, 2025";
    }

    private void OkButton_Click(object sender, RoutedEventArgs e) => this.Close();
}
