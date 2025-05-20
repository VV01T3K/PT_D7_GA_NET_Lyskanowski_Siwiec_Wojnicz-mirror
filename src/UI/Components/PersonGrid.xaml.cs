using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI;

/// <summary>
/// Interaction logic for PersonGrid.xaml
/// </summary>
public partial class PersonGrid : UserControl
{
    private MainViewModel ViewModel =>
        DataContext as MainViewModel
        ?? throw new InvalidOperationException("DataContext is not set.");

    public PersonGrid()
    {
        InitializeComponent();

        if (
            LanguageProficiencyColumn != null
            && typeof(LanguageProficiency).GetInterface("IComparable") != null
        )
        {
            LanguageProficiencyColumn.SortMemberPath = "LanguageProficiency";
        }
    }

    public void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.DataContext is PersonViewModel person)
        {
            ViewModel.SelectedPerson = person;
            ViewModel.DeletePerson();
        }
    }

    private void DataGrid_AddingNewItem(object sender, AddingNewItemEventArgs e)
    {
        var newPerson = new PersonViewModel();
        e.NewItem = newPerson;
        ViewModel.RootPeople.Add(newPerson);
    }

    private void DataGrid_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
    {
        if (e.EditAction == DataGridEditAction.Commit)
        {
            ViewModel.OnPropertyChangedRootPeople();
        }
    }
}
