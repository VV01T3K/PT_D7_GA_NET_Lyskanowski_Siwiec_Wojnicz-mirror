using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using GUI_Application.UI.ViewModel;

namespace GUI_Application.UI;

/// <summary>
/// Interaction logic for MenuBar.xaml
/// </summary>
public partial class MenuBar : UserControl
{
    private MainViewModel ViewModel =>
        DataContext as MainViewModel
        ?? throw new InvalidOperationException("DataContext is not set.");

    public MenuBar()
    {
        InitializeComponent();
    }

    private void GenerateData_Click(object sender, RoutedEventArgs e) =>
        ViewModel.ReGeneratePeople();

    private void Version_Click(object sender, RoutedEventArgs e) => VersionWindow.OpenModal();

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        MessageBoxResult result = MessageBox.Show(
            "Are you sure you want to exit?",
            "Exit Confirmation",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning
        );
        if (result == MessageBoxResult.Yes)
            Application.Current.Shutdown();
    }
}
