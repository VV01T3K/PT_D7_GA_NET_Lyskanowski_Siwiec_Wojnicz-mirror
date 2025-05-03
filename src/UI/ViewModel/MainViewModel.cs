using System.Collections.ObjectModel;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel
{
    internal class MainViewModel : ViewModelBase
    {
        public ObservableCollection<Person> rootPeople { get; set; } = new();

        public MainViewModel()
        {
            rootPeople.Add(Person.PersonFaker.Generate());
            rootPeople.Add(Person.PersonFaker.Generate());
            rootPeople.Add(Person.PersonFaker.Generate());

            foreach (var person in rootPeople)
                Console.Write(person.ToRecursiveString());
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
    }
}
