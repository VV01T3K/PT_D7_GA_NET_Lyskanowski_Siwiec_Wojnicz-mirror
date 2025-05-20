using GUI_Application.PersonNamespace;

namespace GUI_Application.UI.ViewModel;

public class CreatePersonDialogViewModel : ViewModelBase
{
    private PersonViewModel formPerson = new PersonViewModel();
    private bool isEnabled = true;

    public PersonViewModel FormPerson
    {
        get => formPerson;
        set
        {
            formPerson = value;
            OnPropertyChanged();
        }
    }

    public bool IsEnabled
    {
        get => isEnabled;
        set
        {
            isEnabled = value;
            OnPropertyChanged();
        }
    }
}
