using FluentValidation;
using SmartHealthcare.Application.DTOs.Auth;

namespace SmartHealthcare.Application.Validators;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(100);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.NationalCode)
            .NotEmpty()
            .Length(10)
            .Matches(@"^\d{10}$");
        RuleFor(x => x.DateOfBirth).NotEmpty().LessThan(DateTime.UtcNow).WithMessage("Date of birth must be in the past.");
        RuleFor(x => x.Gender).IsInEnum();
        RuleFor(x => x.PhoneNumber).MaximumLength(20);
        RuleFor(x => x.MedicalInsuranceNumber).MaximumLength(50);
        RuleFor(x => x.BloodGroup).MaximumLength(10);
    }
}

