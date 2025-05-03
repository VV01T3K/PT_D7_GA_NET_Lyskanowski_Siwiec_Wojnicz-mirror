using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using Bogus;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz
{
    class Person : INotifyPropertyChanged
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

        public ObservableCollection<Person> Subordinates { get; } = new();

        public Person(
            string firstName,
            string lastName,
            int age,
            Gender personGender,
            string phoneNumber,
            string jobTitle
        )
        {
            FirstName = firstName;
            LastName = lastName;
            Age = age;
            PersonGender = personGender;
            PhoneNumber = phoneNumber;
            JobTitle = jobTitle;
        }

        public Person()
        {
            FirstName = string.Empty;
            LastName = string.Empty;
            PhoneNumber = string.Empty;
            JobTitle = string.Empty;
        }

        public override string ToString() =>
            new StringBuilder()
                .AppendLine($"First Name: {FirstName}")
                .AppendLine($"Last Name: {LastName}")
                .AppendLine($"Age: {Age}")
                .AppendLine($"Gender: {PersonGender}")
                .AppendLine($"Phone Number: {PhoneNumber}")
                .AppendLine($"Job Title: {JobTitle}")
                .AppendLine($"Subordinates: {Subordinates.Count}")
                .ToString();

        public string ToRecursiveString(int level = 0)
        {
            var sb = new StringBuilder();
            var prefix = level == 0 ? "" : new string(' ', level * 4) + "└─";
            sb.AppendLine(prefix + $"{FirstName} {LastName} ({JobTitle})");
            foreach (var sub in Subordinates)
                sb.Append(sub.ToRecursiveString(level + 1));
            return sb.ToString();
        }

        public static readonly Faker<Person> PersonFaker = CreatePersonFaker();

        private static Faker<Person> CreatePersonFaker(int depth = 0)
        {
            const int maxSubordinates = 5;
            const int maxDepth = 3;
            return new Faker<Person>()
                .RuleFor(p => p.FirstName, f => f.Name.FirstName())
                .RuleFor(
                    p => p.PersonGender,
                    (f, p) => p.FirstName.EndsWith('a') ? Gender.Female : Gender.Male
                )
                .RuleFor(p => p.LastName, f => f.Name.LastName())
                .RuleFor(p => p.Age, f => f.Random.Int(18, 80))
                .RuleFor(p => p.PhoneNumber, f => f.Phone.PhoneNumber())
                .RuleFor(p => p.JobTitle, f => f.Name.JobTitle())
                .FinishWith(
                    (f, p) =>
                    {
                        if (depth < maxDepth)
                        {
                            int min = depth == 0 ? maxDepth : 0;
                            var subordinateFaker = CreatePersonFaker(depth + 1);
                            for (int i = 0; i < f.Random.Int(min, maxSubordinates); i++)
                                p.Subordinates.Add(subordinateFaker.Generate());
                        }
                    }
                );
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
