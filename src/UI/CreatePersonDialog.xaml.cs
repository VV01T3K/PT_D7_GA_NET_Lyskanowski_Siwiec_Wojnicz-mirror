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
        // ------ Validation ------
        var errors = new StringBuilder();
        if (string.IsNullOrWhiteSpace(FirstNameTextBox.Text))
            errors.AppendLine("First name is required.");
        else if (FirstNameTextBox.Text.Any(char.IsDigit))
            errors.AppendLine("First name should not contain numbers.");
        if (string.IsNullOrWhiteSpace(LastNameTextBox.Text))
            errors.AppendLine("Last name is required.");
        else if (LastNameTextBox.Text.Any(char.IsDigit))
            errors.AppendLine("Last name should not contain numbers.");
        if (!int.TryParse(AgeTextBox.Text, out int age) || age <= 0)
            errors.AppendLine("Age must be a positive integer.");
        if (GenderComboBox.SelectedItem == null)
            errors.AppendLine("Gender must be selected.");
        if (string.IsNullOrWhiteSpace(PhoneNumberTextBox.Text))
            errors.AppendLine("Phone number is required.");
        else if (!Regex.IsMatch(PhoneNumberTextBox.Text, @"^\d{3}\s\d{3}\s\d{3}$"))
            errors.AppendLine("Phone number must be in format: ### ### ###");
        if (string.IsNullOrWhiteSpace(JobTitleTextBox.Text))
            errors.AppendLine("Job title is required.");

        if (errors.Length > 0)
        {
            MessageBox.Show(
                errors.ToString(),
                "Validation Error",
                MessageBoxButton.OK,
                MessageBoxImage.Warning
            );
            return;
        }
        // ------------------------

        try
        {
            Person newPerson = new Person(
                FirstNameTextBox.Text,
                LastNameTextBox.Text,
                age,
                (Person.Gender)GenderComboBox.SelectedItem!,
                PhoneNumberTextBox.Text,
                JobTitleTextBox.Text,
                new LanguageProficiency(
                    (LanguageProficiency.Language)LanguageComboBox.SelectedItem!,
                    (int)Math.Round(ProficiencySlider.Value)
                )
            );

            if (ViewModel.SelectedPerson != null)
                ViewModel.SelectedPerson.Subordinates.Add(newPerson);
            else
                ViewModel.RootPeople.Add(newPerson);

            ViewModel.SelectedPerson = newPerson;
            ViewModel.UpdateViewRootPeople();

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Error creating person: {ex.Message}",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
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
        String xml = XMLTextBox.Text;
        var deserializer = new XmlSerializer(typeof(Person));
        using (StringReader reader = new StringReader(xml))
        {
            try
            {
                Person newPerson = (Person)deserializer.Deserialize(reader)!;
                if (ViewModel.SelectedPerson != null)
                    ViewModel.SelectedPerson.Subordinates.Add(newPerson);
                else
                    ViewModel.RootPeople.Add(newPerson);

                ViewModel.SelectedPerson = newPerson;

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error creating person: {ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }
        XmlDocument doc = new XmlDocument();
        doc.LoadXml(xml);
        var unique = doc.SelectNodes("//Person")!
            .OfType<XmlElement>()
            .DistinctBy(element => element.GetElementsByTagName("Age")[0]!.InnerText)
            .ToList();
        foreach (var element in unique)
        {
            var newPerson = (Person)deserializer.Deserialize(new StringReader(element.OuterXml))!;
            Console.WriteLine(newPerson);
        }
    }
}
