using System.Collections.ObjectModel;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

public class PersonViewModel : ViewModelBase
{
    private Person _person;

    public Person Person
    {
        get => _person;
        set
        {
            _person = value;
            OnPropertyChanged();
        }
    }

    public PersonViewModel(Person person)
    {
        _person = person ?? new Person();

        Subordinates = new ObservableCollection<PersonViewModel>(
            _person.Subordinates.Select(subordinate => new PersonViewModel(subordinate))
        );
    }

    public PersonViewModel()
        : this(new Person()) { }

    public override string ToString() => _person.ToString();

    public string FirstName
    {
        get => Person.FirstName;
        set
        {
            Person.FirstName = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FullName));
        }
    }

    public string LastName
    {
        get => Person.LastName;
        set
        {
            Person.LastName = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FullName));
        }
    }

    public string FullName
    {
        get => $"{this.FirstName} {LastName}";
    }

    public int Age
    {
        get => Person.Age;
        set
        {
            Person.Age = value;
            OnPropertyChanged();
        }
    }

    public Person.Gender PersonGender
    {
        get => Person.PersonGender;
        set
        {
            Person.PersonGender = value;
            OnPropertyChanged();
        }
    }

    public string PhoneNumber
    {
        get => Person.PhoneNumber;
        set
        {
            Person.PhoneNumber = value;
            OnPropertyChanged();
        }
    }

    public string JobTitle
    {
        get => Person.JobTitle;
        set
        {
            Person.JobTitle = value;
            OnPropertyChanged();
        }
    }

    public LanguageProficiency LanguageProficiency
    {
        get => Person.LanguageProficiency;
        set
        {
            Person.LanguageProficiency = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<PersonViewModel> Subordinates { get; private set; }

    public void AddSubordinate(Person subordinate)
    {
        Person.Subordinates.Add(subordinate);
        Subordinates.Add(new PersonViewModel(subordinate));
        OnPropertyChanged(nameof(Subordinates));
    }

    public void AddSubordinate(PersonViewModel subordinate) =>
        this.AddSubordinate(subordinate.Person);

    public void RemoveSubordinate(Person subordinate)
    {
        Person.Subordinates.Remove(subordinate);
        Subordinates.Remove(new PersonViewModel(subordinate));
        OnPropertyChanged(nameof(Subordinates));
    }

    public void RemoveSubordinate(PersonViewModel subordinate) =>
        this.RemoveSubordinate(subordinate.Person);
}
