using System.Windows;
using System.Windows.Controls;
using GUI_Application.UI.ViewModel;

namespace GUI_Application.UI;

/// <summary>
/// Interaction logic for MultithreadingPanel.xaml
/// </summary>
public partial class MultithreadingPanel : UserControl
{
    public MultithreadingViewModel MultithreadingContext =>
        (MultithreadingViewModel)DataContext
        ?? throw new InvalidOperationException(
            "DataContext is not set or is not of type MultithreadingViewModel."
        );

    public MultithreadingPanel()
    {
        InitializeComponent();

        if (Application.Current.Resources["MainViewModel"] is MainViewModel mainViewModel)
            DataContext = mainViewModel.MultithreadingContext;
    }
}
