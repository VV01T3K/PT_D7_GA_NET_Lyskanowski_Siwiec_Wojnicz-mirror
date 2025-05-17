using System.Collections.ObjectModel;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

internal class MainViewModel : ViewModelBase
{
    private ObservableCollection<Person> _rootPeople = new();
    public ObservableCollection<Person> RootPeople
    {
        get => _rootPeople;
        set
        {
            _rootPeople = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ViewRootPeople));
        }
    }

    private ObservableCollection<Person>? _viewRootPeople;
    public ObservableCollection<Person> ViewRootPeople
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
            RootPeople.Add(Person.Generate(false));
        UpdateViewRootPeople();
    }

    private Person? _selectedPerson;
    public Person? SelectedPerson
    {
        get => _selectedPerson;
        set
        {
            _selectedPerson = value;
            OnPropertyChanged();
        }
    }

    public void CreatePerson()
    {
        if (SelectedPerson == null)
            return;
        Person newPerson = Person.Generate();
        SelectedPerson.Subordinates.Add(newPerson);
        SelectedPerson = newPerson;
        UpdateViewRootPeople();
    }

    public void OnPropertyChangedRootPeople() =>
        RootPeople = new ObservableCollection<Person>(RootPeople.ToList());

    public void UpdateViewRootPeople() =>
        ViewRootPeople = new ObservableCollection<Person>(GetAllPeople());

    public void DeletePerson()
    {
        if (SelectedPerson == null)
            return;

        Person target = SelectedPerson;
        SelectedPerson = null;

        if (RootPeople.Remove(target))
        {
            UpdateViewRootPeople();
            return;
        }

        _ = RootPeople.Any(rootPerson => FindAndRemoveSubordinate(rootPerson, target));

        UpdateViewRootPeople();
    }

    private bool FindAndRemoveSubordinate(Person parent, Person target)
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

    public List<Person> GetAllSubordinates(Person person)
    {
        List<Person> allSubordinates = new();
        foreach (var subordinate in person.Subordinates)
        {
            allSubordinates.Add(subordinate);
            allSubordinates.AddRange(GetAllSubordinates(subordinate));
        }
        return allSubordinates;
    }

    public List<Person> GetAllPeople()
    {
        List<Person> allPeople = new List<Person>();
        foreach (var man in RootPeople)
        {
            allPeople.Add(man);
            allPeople.AddRange(GetAllSubordinates(man));
        }
        return allPeople;
    }
}
