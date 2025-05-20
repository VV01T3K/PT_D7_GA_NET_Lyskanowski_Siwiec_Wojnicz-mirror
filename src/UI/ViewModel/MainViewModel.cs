using System.Collections.ObjectModel;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

public class MainViewModel : ViewModelBase
{
    private readonly MultithreadingViewModel _multithreadingContext = new();
    public MultithreadingViewModel MultithreadingContext
    {
        get => _multithreadingContext;
    }

    private ObservableCollection<PersonViewModel> _rootPeople = [];
    public ObservableCollection<PersonViewModel> RootPeople
    {
        get => _rootPeople;
        set
        {
            _rootPeople = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FlatPeople));
        }
    }

    private ObservableCollection<PersonViewModel>? _flatPeople;
    public ObservableCollection<PersonViewModel> FlatPeople
    {
        get => _flatPeople!;
        set
        {
            _flatPeople = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RootPeople));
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
        UpdateFlatPeople();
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
        UpdateFlatPeople();
    }

    public void AddPerson(Person person) => AddPerson(new PersonViewModel(person));

    public void OnPropertyChangedRootPeople() => RootPeople = new(RootPeople);

    public void UpdateFlatPeople()
    {
        FlatPeople = new ObservableCollection<PersonViewModel>(GetAllPeopleModel());
    }

    public void DeletePerson()
    {
        if (SelectedPerson == null)
            return;

        PersonViewModel target = SelectedPerson;
        SelectedPerson = null;

        if (RootPeople.Remove(target))
        {
            UpdateFlatPeople();
            return;
        }

        _ = RootPeople.Any(rootPerson => FindAndRemoveSubordinate(rootPerson, target));

        UpdateFlatPeople();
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

    public static List<PersonViewModel> GetAllSubordinates(PersonViewModel person)
    {
        List<PersonViewModel> subordinates = new();
        foreach (var subordinate in person.Subordinates)
        {
            subordinates.Add(subordinate);
            subordinates.AddRange(GetAllSubordinates(subordinate));
        }
        return subordinates;
    }

    public List<PersonViewModel> GetAllPeopleModel()
    {
        List<PersonViewModel> allPeople = [];
        foreach (var person in RootPeople)
        {
            allPeople.Add(person);
            allPeople.AddRange(GetAllSubordinates(person));
        }
        return allPeople;
    }

    public List<Person> GetAllPeople() => GetAllPeopleModel().Select(p => p.PersonObject).ToList();
}
