using System.Collections.ObjectModel;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

internal class MainViewModel : ViewModelBase
{
    public ObservableCollection<Person> RootPeople { get; set; } = new();

    public MainViewModel()
    {
        RootPeople.Add(Person.Generate(false));
        RootPeople.Add(Person.Generate(false));
        RootPeople.Add(Person.Generate(false));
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
    }

    public void DeletePerson()
    {
        if (SelectedPerson == null)
            return;

        Person target = SelectedPerson;
        SelectedPerson = null;

        if (RootPeople.Remove(target))
            return;

        _ = RootPeople.Any(rootPerson => FindAndRemoveSubordinate(rootPerson, target));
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
