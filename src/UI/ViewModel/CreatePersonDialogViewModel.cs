using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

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
