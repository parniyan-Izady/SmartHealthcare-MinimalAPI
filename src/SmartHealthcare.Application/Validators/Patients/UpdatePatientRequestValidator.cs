using FluentValidation;
using SmartHealthcare.Application.DTOs.Patient;

namespace SmartHealthcare.Application.Validators;

public class UpdatePatientRequestValidator : AbstractValidator<UpdatePatientRequest>
{
    public UpdatePatientRequestValidator()
    {
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(20);
        RuleFor(x => x.MedicalInsuranceNumber).MaximumLength(50);
    }
}
