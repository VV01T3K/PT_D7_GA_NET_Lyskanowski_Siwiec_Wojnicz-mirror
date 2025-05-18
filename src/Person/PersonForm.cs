namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;

public class PersonForm
{
    public Person GetPerson()
    {
        try
        {
            return new Person
            {
                FirstName = FirstName!,
                LastName = LastName!,
                Age = (int)Age!,
                PhoneNumber = PhoneNumber!,
                JobTitle = JobTitle!,
                PersonGender = (Person.Gender)PersonGender!,
                LanguageProficiency = new LanguageProficiency
                {
                    LanguageName = (LanguageProficiency.Language)LanguageName!,
                    ProficiencyLevel = (int)ProficiencyLevel!,
                },
            };
        }
        catch (Exception e)
        {
            throw new InvalidOperationException("Error while creating Person object", e);
        }
    }

    public static Person GetPerson(PersonForm personForm) => personForm.GetPerson();

    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public int? Age { get; set; }
    public string? PhoneNumber { get; set; }
    public string? JobTitle { get; set; }
    public Person.Gender? PersonGender { get; set; }
    public LanguageProficiency.Language? LanguageName { get; set; }
    public int? ProficiencyLevel { get; set; }

    public PersonForm(Person person)
    {
        this.fillFirstName(person.FirstName)
            .fillLastName(person.LastName)
            .fillAge(person.Age.ToString())
            .fillPhoneNumber(person.PhoneNumber)
            .fillJobTitle(person.JobTitle)
            .fillPersonGender(person.PersonGender)
            .fillLanguage(
                person.LanguageProficiency.LanguageName,
                person.LanguageProficiency.ProficiencyLevel.ToString()
            );
    }

    public PersonForm fillFirstName(string? firstName)
    {
        FirstName = firstName;
        return this;
    }

    public PersonForm fillLastName(string? lastName)
    {
        LastName = lastName;
        return this;
    }

    public PersonForm fillAge(string? age)
    {
        Age = int.TryParse(age, out var parsedAge) ? parsedAge : null;
        return this;
    }

    public PersonForm fillPhoneNumber(string? phoneNumber)
    {
        PhoneNumber = phoneNumber;
        return this;
    }

    public PersonForm fillJobTitle(string? jobTitle)
    {
        JobTitle = jobTitle;
        return this;
    }

    public PersonForm fillPersonGender(object? personGender)
    {
        PersonGender = (Person.Gender?)personGender;
        return this;
    }

    public PersonForm fillLanguage(object? languageName, string? proficiencyLevel)
    {
        LanguageName = (LanguageProficiency.Language?)languageName;
        ProficiencyLevel = int.TryParse(proficiencyLevel, out var parsedLevel) ? parsedLevel : null;
        return this;
    }
}
