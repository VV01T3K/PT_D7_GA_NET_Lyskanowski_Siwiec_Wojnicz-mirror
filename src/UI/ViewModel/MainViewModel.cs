using System.Collections.ObjectModel;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

public class MainViewModel : ViewModelBase
{
    private ObservableCollection<PersonViewModel> _rootPeople = [];
    public ObservableCollection<PersonViewModel> RootPeople
    {
        get => _rootPeople;
        set
        {
            _rootPeople = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ViewRootPeople));
        }
    }

    private ObservableCollection<PersonViewModel>? _viewRootPeople;
    public ObservableCollection<PersonViewModel> ViewRootPeople
    {
        get => _viewRootPeople!;
        set
        {
            _viewRootPeople = value;
            OnPropertyChanged();
        }
    }

    public MainViewModel()
    {
        ReGeneratePeople();
    }

    public void ReGeneratePeople()
    {
        SelectedPerson = null;
        RootPeople.Clear();
        for (int i = 0; i < 10; i++)
            RootPeople.Add(new PersonViewModel(Person.Generate(false)));
        UpdateViewRootPeople();
    }

    private PersonViewModel? _selectedPerson;
    public PersonViewModel? SelectedPerson
    {
        get => _selectedPerson;
        set
        {
            _selectedPerson = value;
            OnPropertyChanged();
        }
    }

    public void AddPerson(PersonViewModel person)
    {
        if (SelectedPerson is null)
            RootPeople.Add(person);
        else
            SelectedPerson.AddSubordinate(person);

        SelectedPerson = person;
        UpdateViewRootPeople();
    }

    public void AddPerson(Person person) => AddPerson(new PersonViewModel(person));

    public void OnPropertyChangedRootPeople() => RootPeople = new(RootPeople);

    public void UpdateViewRootPeople() =>
        ViewRootPeople = new ObservableCollection<PersonViewModel>(
            GetAllPeople().Select(p => new PersonViewModel(p)).ToList()
        );

    public void DeletePerson()
    {
        if (SelectedPerson == null)
            return;

        PersonViewModel target = SelectedPerson;
        SelectedPerson = null;

        if (RootPeople.Remove(target))
        {
            UpdateViewRootPeople();
            return;
        }

        _ = RootPeople.Any(rootPerson => FindAndRemoveSubordinate(rootPerson, target));

        UpdateViewRootPeople();
    }

    private bool FindAndRemoveSubordinate(PersonViewModel parent, PersonViewModel target)
    {
        if (parent == target)
            return true;
        if (parent.Subordinates.Remove(target))
        {
            SelectedPerson = parent;
            return true;
        }
        return parent.Subordinates.Any(subordinate =>
            FindAndRemoveSubordinate(subordinate, target)
        );
    }

    public static List<Person> GetAllSubordinates(Person person)
    {
        List<Person> subordinates = [];
        foreach (var subordinate in person.Subordinates)
        {
            subordinates.Add(subordinate);
            subordinates.AddRange(GetAllSubordinates(subordinate));
        }
        return subordinates;
    }

    public List<Person> GetAllPeople()
    {
        List<Person> allPeople = [];
        foreach (var person in RootPeople)
        {
            allPeople.Add(person.PersonObject);
            allPeople.AddRange(GetAllSubordinates(person.PersonObject));
        }
        return allPeople;
    }
}
