using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using FluentValidation;
using PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.UI.ViewModel;

public class PersonViewModel : ViewModelBase, IDataErrorInfo
{
    private readonly Person _person;

    public Person PersonObject
    {
        get => _person;
        init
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

    public Guid ID
    {
        get => PersonObject.ID;
    }

    public string FirstName
    {
        get => PersonObject.FirstName;
        set
        {
            if (!ValidateOnPropertyChanged(value))
                return;

            PersonObject.FirstName = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FullName));
        }
    }

    public string LastName
    {
        get => PersonObject.LastName;
        set
        {
            if (!ValidateOnPropertyChanged(value))
                return;
            PersonObject.LastName = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FullName));
        }
    }

    public string FullName
    {
        get => $"{FirstName} {LastName}";
    }

    public string AgeString
    {
        get => PersonObject.Age.ToString();
        set
        {
            try
            {
                if (string.IsNullOrEmpty(value))
                    return;

                if (!int.TryParse(value, out var age))
                    throw new FormatException("Invalid age format");

                Age = age;
            }
            catch (FormatException ex)
            {
                MessageBox.Show(ex.Message, "Validation Error", MessageBoxButton.OK);
            }
        }
    }
    public int Age
    {
        get => PersonObject.Age;
        set
        {
            if (!ValidateOnPropertyChanged(value))
                return;
            PersonObject.Age = value;
            OnPropertyChanged();
        }
    }

    public Person.Gender PersonGender
    {
        get => PersonObject.PersonGender;
        set
        {
            if (!ValidateOnPropertyChanged(value))
                return;
            PersonObject.PersonGender = value;
            OnPropertyChanged();
            PersonObject.GetType().GetProperties().ToList().ForEach(p => OnPropertyChanged(p.Name));
        }
    }

    public string PhoneNumber
    {
        get => PersonObject.PhoneNumber;
        set
        {
            if (!ValidateOnPropertyChanged(value))
                return;
            PersonObject.PhoneNumber = value;
            OnPropertyChanged();
        }
    }

    public string JobTitle
    {
        get => PersonObject.JobTitle;
        set
        {
            if (!ValidateOnPropertyChanged(value))
                return;
            PersonObject.JobTitle = value;
            OnPropertyChanged();
        }
    }

    public LanguageProficiency LanguageProficiency
    {
        get => PersonObject.LanguageProficiency;
        set
        {
            if (!ValidateOnPropertyChanged(value))
                return;
            PersonObject.LanguageProficiency = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<PersonViewModel> Subordinates { get; private set; }

    public void AddSubordinate(Person subordinate)
    {
        PersonObject.Subordinates.Add(subordinate);
        Subordinates.Add(new PersonViewModel(subordinate));
        OnPropertyChanged(nameof(Subordinates));
    }

    public void AddSubordinate(PersonViewModel subordinate) =>
        this.AddSubordinate(subordinate.PersonObject);

    public void RemoveSubordinate(Person subordinate)
    {
        PersonObject.Subordinates.Remove(subordinate);
        Subordinates.Remove(new PersonViewModel(subordinate));
        OnPropertyChanged(nameof(Subordinates));
    }

    public void RemoveSubordinate(PersonViewModel subordinate) =>
        this.RemoveSubordinate(subordinate.PersonObject);

    public string Error
    {
        get
        {
            var result = PersonValidator.Instance.Validate(PersonObject);

            var errors = string.Join(
                Environment.NewLine,
                result.Errors.Select(e => e.ErrorMessage)
            );

            return result.IsValid ? string.Empty : errors;
        }
    }

    public string this[string propertyName]
    {
        get
        {
            var validator = new PersonValidator();
            var result = validator.Validate(PersonObject);

            if (result.IsValid || string.IsNullOrEmpty(propertyName))
                return string.Empty;

            var propertyErrors = result.Errors.Where(e => e.PropertyName == propertyName);
            return propertyErrors.Any()
                ? string.Join(Environment.NewLine, propertyErrors.Select(e => e.ErrorMessage))
                : string.Empty;
        }
    }

    public override bool Equals(object? obj)
    {
        if (obj is PersonViewModel other)
            return _person.Equals(other._person);
        if (obj is Person person)
            return _person.Equals(person);
        return false;
    }

    public override int GetHashCode()
    {
        return _person.GetHashCode();
    }

    private static bool ValidateOnPropertyChanged(
        object? value,
        [CallerMemberName] string propertyName = null!
    )
    {
        string errorMessage;
        bool isValid = PersonValidator.ValidateProperty(value, propertyName, out errorMessage);

        if (!isValid)
        {
            MessageBox.Show(
                errorMessage,
                "Validation Errors",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
            return false;
        }

        return true;
    }
}
