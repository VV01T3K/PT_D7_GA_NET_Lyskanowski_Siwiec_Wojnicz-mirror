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
            LanguageProficiencyColumn is DataGridTemplateColumn
            && typeof(LanguageProficiency).GetInterface("IComparable") != null
        )
        {
            LanguageProficiencyColumn.SortMemberPath = "LanguageProficiency";
        }

        var propertyNames = typeof(Person)
            .GetProperties()
            .Select(p =>
            {
                var name = p.Name;
                if (name == "ID" || name == "Subordinates")
                    return null;

                if (p.PropertyType.GetInterface("IComparable") == null)
                    return null;

                return name;
            })
            .Where(name => name != null)
            .ToList();

        SearchComboBox.ItemsSource = propertyNames;

        if (propertyNames.Any())
            SearchComboBox.SelectedItem = propertyNames[0];
    }

    public void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        var searched = ViewModel
            .GetAllPeople()
            .ToList()
            .Where(p =>
                p.GetType()
                    .GetProperty(SearchComboBox.SelectedItem.ToString())
                    ?.GetValue(p)
                    .ToString()
                    .Contains(SearchTextBox.Text) == true
            );

        ViewModel.ViewRootPeople = new ObservableCollection<Person>(searched);
    }

    public void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.ViewRootPeople = ViewModel.RootPeople;
        SearchTextBox.Text = string.Empty;
    }
}
