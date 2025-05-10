using System.Collections.ObjectModel;
using System.Text;
using Bogus;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace
{
    class Person
    {
        public enum Gender
        {
            Male,
            Female,
        }

        public string FirstName { get; private set; }
        public string LastName { get; private set; }
        public string FullName => $"{FirstName} {LastName}";
        public int Age { get; private set; }
        public Gender PersonGender { get; private set; }
        public string PhoneNumber { get; private set; }
        public string JobTitle { get; private set; }
        public LanguageProficiency LanguageProficiency { get; private set; }

        public ObservableCollection<Person> Subordinates { get; } = new();

        public Person(
            string firstName,
            string lastName,
            int age,
            Gender personGender,
            string phoneNumber,
            string jobTitle,
            LanguageProficiency languageProficiency
        )
        {
            FirstName = firstName;
            LastName = lastName;
            Age = age;
            PersonGender = personGender;
            PhoneNumber = phoneNumber;
            JobTitle = jobTitle;
            LanguageProficiency = languageProficiency;
        }

        public Person()
        {
            FirstName = string.Empty;
            LastName = string.Empty;
            PhoneNumber = string.Empty;
            JobTitle = string.Empty;
            LanguageProficiency = null!;
        }

        public override string ToString() =>
            new StringBuilder()
                .AppendLine($"First Name: {FirstName}")
                .AppendLine($"Last Name: {LastName}")
                .AppendLine($"Age: {Age}")
                .AppendLine($"Gender: {PersonGender}")
                .AppendLine($"Phone Number: {PhoneNumber}")
                .AppendLine($"Job Title: {JobTitle}")
                .AppendLine($"Language Proficiency: {LanguageProficiency}")
                .AppendLine($"SubordinatesCount: {Subordinates.Count}")
                .AppendLine(Subordinates.Count > 0 ? "Subordinates:" : "")
                .AppendLine(
                    $"{string.Join("  ------\n", Subordinates.Select(s => s.ToStringIndented()))}"
                )
                .ToString();

        private string ToStringIndented(int depth = 1, string indent = "  ") =>
            new StringBuilder()
                .AppendLine($"{indent}First Name: {FirstName}")
                .AppendLine($"{indent}Last Name: {LastName}")
                .AppendLine($"{indent}Age: {Age}")
                .AppendLine($"{indent}Gender: {PersonGender}")
                .AppendLine($"{indent}Phone Number: {PhoneNumber}")
                .AppendLine($"{indent}Job Title: {JobTitle}")
                .AppendLine($"{indent}Language Proficiency: {LanguageProficiency}")
                .AppendLine($"{indent}SubordinatesCount: {Subordinates.Count}")
                .Append(Subordinates.Count > 0 ? $"{indent}Subordinates:\n" : "")
                .Append(
                    $"{string.Join("", Subordinates.Select(s => s.ToStringIndented(++depth, new string(' ', depth * 2))))}"
                )
                .ToString();

        // takie troche na odwal się to generowanie, bo i tak niezbyt potrzebne
        public static Person Generate(bool single = true)
        {
            if (!single)
                return CreatePersonFaker(3, 5).Generate();
            var person = CreatePersonFaker(0, 0).Generate();
            person.Subordinates.Clear();
            return person;
        }

        private static Faker<Person> CreatePersonFaker(
            int maxDepth = 5,
            int maxSubordinates = 5,
            int depth = 0
        )
        {
            return new Faker<Person>("pl")
                .RuleFor(p => p.FirstName, f => f.Name.FirstName())
                .RuleFor(
                    p => p.PersonGender,
                    (f, p) => p.FirstName.EndsWith('a') ? Gender.Female : Gender.Male
                )
                .RuleFor(p => p.LastName, f => f.Name.LastName())
                .RuleFor(p => p.Age, f => f.Random.Int(18, 80))
                .RuleFor(p => p.PhoneNumber, f => f.Phone.PhoneNumber("### ### ###"))
                .RuleFor(p => p.JobTitle, f => f.Name.JobTitle())
                .RuleFor(
                    p => p.LanguageProficiency,
                    f => new LanguageProficiency(
                        (LanguageProficiency.Language)f.Random.Int(0, 9),
                        f.Random.Int(1, 10)
                    )
                )
                .FinishWith(
                    (f, p) =>
                    {
                        if (depth < maxDepth - 1)
                        {
                            var subordinateFaker = CreatePersonFaker(
                                maxDepth,
                                maxSubordinates,
                                depth + 1
                            );
                            for (int i = 0; i < f.Random.Int(1, maxSubordinates); i++)
                                p.Subordinates.Add(subordinateFaker.Generate());
                        }
                    }
                );
        }
    }
}
