using System.Windows;
using System.Windows.Controls;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.src.UI;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI
{
    /// <summary>
    /// Interaction logic for LeftPanel.xaml
    /// </summary>
    public partial class LeftPanel : UserControl
    {
        private MainViewModel ViewModel =>
            DataContext as MainViewModel
            ?? throw new InvalidOperationException("DataContext is not set.");

        public LeftPanel()
        {
            InitializeComponent();
        }

        private void PersonTreeView_SelectedPersonChanged(
            object sender,
            RoutedPropertyChangedEventArgs<object> e
        ) => ViewModel.SelectedPerson = e.NewValue as Person;

        private void CreateMenuPerson_Click(object sender, RoutedEventArgs e) =>
            new CreatePersonDialog()
                .SetViewModel(ViewModel)
                .SetOwner(Window.GetWindow(this))
                .ShowDialogWindow();

        private void CreateRootPerson_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.SelectedPerson = null;
            new CreatePersonDialog()
                .SetViewModel(ViewModel)
                .SetOwner(Window.GetWindow(this))
                .ShowDialogWindow();
        }

        private void DeleteMenuPerson_Click(object sender, RoutedEventArgs e) =>
            ViewModel.DeletePerson();

        private void TextBlock_ContextMenuOpening(object sender, ContextMenuEventArgs e) =>
            ViewModel.SelectedPerson = (sender as TextBlock)?.Tag as Person;
    }
}
