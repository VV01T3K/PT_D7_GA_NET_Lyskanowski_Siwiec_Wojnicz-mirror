using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls; // Added for TextBox
using System.Xml;
using System.Xml.Serialization;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI;

/// <summary>
/// Interaction logic for CreatePersonDialog.xaml
/// </summary>
public partial class CreatePersonDialog : Window
{
    private MainViewModel ViewModel = null!;
    private readonly TextBox[] textFields;

    public CreatePersonDialog()
    {
        InitializeComponent();

        GenderComboBox.ItemsSource = Enum.GetValues(typeof(Person.Gender));
        LanguageComboBox.ItemsSource = Enum.GetValues(typeof(LanguageProficiency.Language));
        LanguageComboBox.SelectedIndex = 0;

        ProficiencySlider.ValueChanged += (s, e) =>
        {
            if (ProficiencyLevelText != null)
                ProficiencyLevelText.Text = Math.Round(e.NewValue).ToString();
        };

        textFields = new TextBox[]
        {
            FirstNameTextBox,
            LastNameTextBox,
            AgeTextBox,
            PhoneNumberTextBox,
            JobTitleTextBox,
        };
    }

    internal CreatePersonDialog SetViewModel(MainViewModel viewModel)
    {
        ViewModel = viewModel;
        return this;
    }

    internal CreatePersonDialog SetOwner(Window owner)
    {
        Owner = owner;
        return this;
    }

    internal CreatePersonDialog ShowDialogWindow()
    {
        ParentPersonText.Text = ViewModel.SelectedPerson?.FullName ?? "(No parent)";
        ShowDialog();
        return this;
    }

    private void UseRandomValues_Click(object sender, RoutedEventArgs e)
    {
        if (UseRandomValues.IsChecked ?? false)
        {
            var randomPerson = Person.Generate();
            FirstNameTextBox.Text = randomPerson.FirstName;
            LastNameTextBox.Text = randomPerson.LastName;
            AgeTextBox.Text = randomPerson.Age.ToString();
            PhoneNumberTextBox.Text = randomPerson.PhoneNumber;
            JobTitleTextBox.Text = randomPerson.JobTitle;
            GenderComboBox.SelectedItem = randomPerson.PersonGender;
            LanguageComboBox.SelectedItem = randomPerson.LanguageProficiency.LanguageName;
            ProficiencySlider.Value = randomPerson.LanguageProficiency.ProficiencyLevel;

            GenderComboBox.IsEnabled = false;
            LanguageComboBox.IsEnabled = false;
            ProficiencySlider.IsEnabled = false;
            foreach (var field in textFields)
                field.IsEnabled = false;
        }
        else
        {
            GenderComboBox.IsEnabled = true;
            LanguageComboBox.IsEnabled = true;
            ProficiencySlider.IsEnabled = true;
            foreach (var field in textFields)
                field.IsEnabled = true;
        }
    }

    private void CreateButton_Click(object sender, RoutedEventArgs e)
    {
        // Person? newPerson = PersonFormValidator.ValidateWindowed(
        //     new PersonForm()
        //         .fillFirstName(FirstNameTextBox.Text)
        //         .fillLastName(LastNameTextBox.Text)
        //         .fillAge(AgeTextBox.Text)
        //         .fillPhoneNumber(PhoneNumberTextBox.Text)
        //         .fillJobTitle(JobTitleTextBox.Text)
        //         .fillPersonGender(GenderComboBox.SelectedItem)
        //         .fillLanguage(LanguageComboBox.SelectedItem, ProficiencyLevelText.Text)
        // );

        // if (newPerson == null)
        //     return;

        // ViewModel.AddPerson(newPerson);

        DialogResult = true;
        Close();
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        foreach (var field in textFields)
            field.Clear();

        GenderComboBox.SelectedItem = null;
        LanguageComboBox.SelectedIndex = 0;
        ProficiencySlider.Value = 5;
        UseRandomValues.IsChecked = false;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void CreateWithXml_Click(object sender, RoutedEventArgs e)
    {
        // String xml = XMLTextBox.Text;
        // if (string.IsNullOrWhiteSpace(xml))
        // {
        //     MessageBox.Show(
        //         "XML cannot be empty.",
        //         "Error",
        //         MessageBoxButton.OK,
        //         MessageBoxImage.Error
        //     );
        //     return;
        // }
        // var deserializer = new XmlSerializer(typeof(Person));
        // using (StringReader reader = new StringReader(xml))
        // {
        //     try
        //     {
        //         Person newPerson = (Person)deserializer.Deserialize(reader)!;
        //         if (ViewModel.SelectedPerson != null)
        //             ViewModel.SelectedPerson.Subordinates.Add(newPerson);
        //         else
        //             ViewModel.RootPeople.Add(newPerson);

        //         ViewModel.SelectedPerson = newPerson;

        //         DialogResult = true;
        //         Close();
        //     }
        //     catch (Exception ex)
        //     {
        //         MessageBox.Show(
        //             $"Error creating person: {ex.Message}",
        //             "Error",
        //             MessageBoxButton.OK,
        //             MessageBoxImage.Error
        //         );
        //     }
        // }
        // XmlDocument doc = new XmlDocument();
        // doc.LoadXml(xml);
        // var unique = doc.SelectNodes("//Person")!
        //     .OfType<XmlElement>()
        //     .DistinctBy(element => element.GetElementsByTagName("Age")[0]!.InnerText)
        //     .ToList();
        // foreach (var element in unique)
        // {
        //     var newPerson = (Person)deserializer.Deserialize(new StringReader(element.OuterXml))!;
        //     Console.WriteLine(newPerson);
        // }
    }
}
