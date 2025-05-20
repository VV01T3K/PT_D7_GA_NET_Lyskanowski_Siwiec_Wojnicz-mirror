using System.Windows;
using System.Windows.Controls;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI;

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
