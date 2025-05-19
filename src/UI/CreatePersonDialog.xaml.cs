using System.IO;
using System.Windows;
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
    private MainViewModel MainViewModel = null!;

    private CreatePersonDialogViewModel FormContext = new();

    public CreatePersonDialog()
    {
        InitializeComponent();

        DataContext = FormContext;

        GenderComboBox.ItemsSource = Enum.GetValues(typeof(Person.Gender));
        LanguageComboBox.ItemsSource = Enum.GetValues(typeof(LanguageProficiency.Language));
        LanguageComboBox.SelectedIndex = 0;
        GenderComboBox.SelectedIndex = 0;

        ProficiencySlider.ValueChanged += (s, e) =>
        {
            if (ProficiencyLevelText != null)
                ProficiencyLevelText.Text = Math.Round(e.NewValue).ToString();
        };
    }

    internal CreatePersonDialog SetViewModel(MainViewModel viewModel)
    {
        MainViewModel = viewModel;
        return this;
    }

    internal CreatePersonDialog SetOwner(Window owner)
    {
        Owner = owner;
        return this;
    }

    internal CreatePersonDialog ShowDialogWindow()
    {
        ParentPersonText.Text = MainViewModel.SelectedPerson?.FullName ?? "(No parent)";
        ShowDialog();
        return this;
    }

    private void UseRandomValues_Click(object sender, RoutedEventArgs e)
    {
        if (UseRandomValues.IsChecked ?? false)
        {
            FormContext.FormPerson = new PersonViewModel(Person.Generate());
            FormContext.IsEnabled = false;
        }
        else
            FormContext.IsEnabled = true;
    }

    private void CreateButton_Click(object sender, RoutedEventArgs e)
    {
        var errors = FormContext.FormPerson.Error;

        if (!string.IsNullOrEmpty(errors))
        {
            MessageBox.Show(
                errors,
                "Validation Errors",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
            return;
        }

        MainViewModel.AddPerson(FormContext.FormPerson.PersonObject);
        DialogResult = true;
        Close();
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        FormContext.FormPerson = new PersonViewModel();

        GenderComboBox.SelectedItem = 0;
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
        string xml = XMLTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(xml))
        {
            MessageBox.Show(
                "XML cannot be empty.",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
            return;
        }

        var deserializer = new XmlSerializer(typeof(Person));

        try
        {
            XmlDocument doc = new XmlDocument();
            try
            {
                doc.LoadXml(xml);
            }
            catch
            {
                try
                {
                    doc.LoadXml($"<Root>{xml}</Root>");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Invalid XML format: {ex.Message}",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );
                    return;
                }
            }

            var personElements = doc.SelectNodes("//Person");
            if (personElements == null || personElements.Count == 0)
            {
                try
                {
                    using (StringReader reader = new StringReader(xml))
                    {
                        Person newPerson = (Person)deserializer.Deserialize(reader)!;
                        MainViewModel.AddPerson(newPerson);

                        DialogResult = true;
                        Close();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"No valid Person elements found in XML: {ex.Message}",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );
                }
                return;
            }

            foreach (XmlElement element in personElements)
            {
                using (StringReader reader = new StringReader(element.OuterXml))
                {
                    Person newPerson = (Person)deserializer.Deserialize(reader)!;
                    MainViewModel.AddPerson(newPerson);
                }
            }

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Error creating person from XML: {ex.Message}",
                "Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
    }
}
