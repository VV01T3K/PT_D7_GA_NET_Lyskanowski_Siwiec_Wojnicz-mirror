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

        // nie wiem czy ma wyświetlać subordynatów -> subordynatów, czy tylko tych bezpośrednich
        public override string ToString() =>
            new StringBuilder()
                .AppendLine($"First Name: {FirstName}")
                .AppendLine($"Last Name: {LastName}")
                .AppendLine($"Age: {Age}")
                .AppendLine($"Gender: {PersonGender}")
                .AppendLine($"Phone Number: {PhoneNumber}")
                .AppendLine($"Job Title: {JobTitle}")
                .AppendLine($"SubordinatesCount: {Subordinates.Count}")
                .AppendLine($"{(Subordinates.Count > 0 ? "Subordinates:" : "")}")
                .AppendLine($"{string.Join("\n", Subordinates.Select(s => s.ToStringFlat()))}")
                .ToString();

        // dziwna nazwa, ale nie wiem jak inaczej to nazwać
        private string ToStringFlat() =>
            new StringBuilder()
                .AppendLine($"\tFirst Name: {FirstName}")
                .AppendLine($"\tLast Name: {LastName}")
                .AppendLine($"\tAge: {Age}")
                .AppendLine($"\tGender: {PersonGender}")
                .AppendLine($"\tPhone Number: {PhoneNumber}")
                .AppendLine($"\tJob Title: {JobTitle}")
                .AppendLine($"\tSubordinatesCount: {Subordinates.Count}")
                .ToString();

        // only for debugging purposes (in console)
        public string ToRecursiveString(int level = 0)
        {
            var sb = new StringBuilder();
            var prefix = level == 0 ? "" : new string(' ', level * 4) + "└─";
            sb.AppendLine(prefix + $"{FirstName} {LastName} ({JobTitle})");
            foreach (var sub in Subordinates)
                sb.Append(sub.ToRecursiveString(level + 1));
            return sb.ToString();
        }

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

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
