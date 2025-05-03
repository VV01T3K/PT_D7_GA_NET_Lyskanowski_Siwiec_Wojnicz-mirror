using System.Windows;
using System.Windows.Controls;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI
{
    /// <summary>
    /// Interaction logic for MenuBar.xaml
    /// </summary>
    public partial class MenuBar : UserControl
    {
        public MenuBar()
        {
            InitializeComponent();
        }

        private void GenerateData_Click(object sender, RoutedEventArgs e)
        {
            // Generate recursive objects
        }

        private void Version_Click(object sender, RoutedEventArgs e)
        {
            VersionWindow.OpenModal();
        }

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
}
