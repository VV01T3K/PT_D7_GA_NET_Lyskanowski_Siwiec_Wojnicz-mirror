using System.Windows;
using FluentValidation;
using FluentValidation.Internal;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;

public class PersonValidator : AbstractValidator<Person>
{
    public static PersonValidator Instance { get; } = new PersonValidator();

    public PersonValidator()
    {
        RuleFor(person => person.FirstName)
            .NotNull()
            .NotEmpty()
            .WithMessage("First name is required.")
            .Length(2, 50)
            .WithMessage("First name must be between 2 and 50 characters long.")
            .Must(name => name != null && !name.Any(char.IsDigit))
            .WithMessage("First name should not contain numbers.");

        RuleFor(person => person.LastName)
            .NotNull()
            .NotEmpty()
            .WithMessage("Last name is required.")
            .Length(2, 50)
            .WithMessage("Last name must be between 2 and 50 characters long.")
            .Must(name => name != null && !name.Any(char.IsDigit))
            .WithMessage("Last name should not contain numbers.");

        RuleFor(person => person.Age)
            .NotNull()
            .WithMessage("Age is required.")
            .Must(age => int.TryParse(age.ToString(), out _))
            .WithMessage("Age must be a numeric value.")
            .GreaterThan(0)
            .WithMessage("Age must be a positive integer.")
            .InclusiveBetween(0, 120)
            .WithMessage("Age must be between 0 and 120.");

        RuleFor(person => person.PersonGender)
            .NotNull()
            .IsInEnum()
            .WithMessage("Gender is required.");

        RuleFor(person => person.PhoneNumber)
            .NotNull()
            .NotEmpty()
            .WithMessage("Phone number is required.")
            .Matches(@"^\d{3}\s\d{3}\s\d{3}$")
            .WithMessage("Phone number must be in format: ### ### ###");

        RuleFor(person => person.JobTitle).NotEmpty().WithMessage("Job title is required.");

        RuleFor(person => person.LanguageProficiency.LanguageName)
            .NotNull()
            .IsInEnum()
            .WithMessage("Language name is required.");

        RuleFor(person => person.LanguageProficiency.ProficiencyLevel)
            .NotNull()
            .WithMessage("Proficiency level is required.")
            .InclusiveBetween(1, 10)
            .WithMessage("Proficiency level must be between 1 and 10.")
            .Must(level => level % 1 == 0)
            .WithMessage("Proficiency level must be an integer.");
    }

    public static bool ValidateProperty(
        object? propertyValue,
        string propertyName,
        out string errorMessage
    )
    {
        var validator = Instance; // Use the singleton instance
        var person = new Person();

        // Set the property value on the person object using reflection
        typeof(Person).GetProperty(propertyName)?.SetValue(person, propertyValue);

        // Use a selector to validate just the specific property
        var validationResult = validator.Validate(
            person,
            selector => selector.IncludeProperties(propertyName)
        );

        if (validationResult.IsValid)
        {
            errorMessage = string.Empty;
            return true;
        }

        // Join all error messages for this property
        errorMessage = string.Join(
            Environment.NewLine,
            validationResult.Errors.Select(e => e.ErrorMessage)
        );

        return false;
    }

    public static Person? ValidateWindowed(Person person)
    {
        var result = new PersonValidator().Validate(person);

        if (!result.IsValid)
        {
            var errors = string.Join(
                Environment.NewLine,
                result.Errors.Select(e => e.ErrorMessage)
            );
            MessageBox.Show(
                errors,
                "Validation Errors",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );

            return null;
        }

        return person;
    }
}
