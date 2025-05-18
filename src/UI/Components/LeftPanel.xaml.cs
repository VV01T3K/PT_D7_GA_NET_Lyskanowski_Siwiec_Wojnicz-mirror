using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Serialization;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI;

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
    ) => ViewModel.SelectedPerson = e.NewValue as PersonViewModel;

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

    private IEnumerable<dynamic> QueryPeople() =>
        ViewModel
            .GetAllPeople()
            .Where((person, idx) => idx % 2 == 1)
            .Select(person => new
            {
                SUM_OF = person.LanguageProficiency.ProficiencyLevel,
                UPPERCASE = person.LanguageProficiency.LanguageName.ToString().ToUpper(),
            });

    private void LINQ_First(object sender, RoutedEventArgs e)
    {
        var query = QueryPeople();
        foreach (var value in query)
        {
            Console.WriteLine($"Language: {value.UPPERCASE}, Proficiency: {value.SUM_OF}");
        }
    }

    private void LINQ_Second(object sender, RoutedEventArgs e)
    {
        var query = QueryPeople()
            .GroupBy(item => item.UPPERCASE)
            .Select(group => new
            {
                UPPERCASE = group.Key,
                AVG = group.Average(item => item.SUM_OF),
            });
        foreach (var group in query)
        {
            Console.WriteLine($"Group: {group.UPPERCASE}, Average: {group.AVG}");
        }
    }

    private void SerializePerson_Click(object sender, RoutedEventArgs e)
    {
        var selectedPerson = ViewModel.SelectedPerson;
        if (selectedPerson == null)
            return;
        var serializer = new XmlSerializer(typeof(Person));
        using (var writer = new StringWriter())
        {
            serializer.Serialize(writer, selectedPerson.PersonObject);
            Console.Write(writer.ToString());
        }
    }

    private void DeleteMenuPerson_Click(object sender, RoutedEventArgs e) =>
        ViewModel.DeletePerson();

    private void TextBlock_ContextMenuOpening(object sender, ContextMenuEventArgs e) =>
        ViewModel.SelectedPerson = (sender as TextBlock)?.Tag as PersonViewModel;

    private void CreateHTML_Click(object sender, RoutedEventArgs e)
    {
        XHtmlConverter.ConvertToXHtml(ViewModel.GetAllPeople(), "converted.html");
        MessageBox.Show(
            "HTML file created successfully.",
            "Success",
            MessageBoxButton.OK,
            MessageBoxImage.Information
        );
    }
}
