using System.Windows;
using FluentValidation;

namespace PT_D7_GA_NET_Lyskanowski_Siwiec_Wojnicz.PersonNamespace;

public class PersonFormValidator : AbstractValidator<PersonForm>
{
    public PersonFormValidator()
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

        RuleFor(person => person.LanguageName)
            .NotNull()
            .IsInEnum()
            .WithMessage("Language name is required.");

        RuleFor(person => person.ProficiencyLevel)
            .NotNull()
            .WithMessage("Proficiency level is required.")
            .InclusiveBetween(1, 10)
            .WithMessage("Proficiency level must be between 1 and 10.")
            .Must(level => level % 1 == 0)
            .WithMessage("Proficiency level must be an integer.");
    }

    public static Person? ValidateWindowed(PersonForm personForm)
    {
        var result = new PersonFormValidator().Validate(personForm);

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

        return personForm.GetPerson();
    }
}
