using FluentValidation;
using SmartHealthcare.Application.DTOs.Doctor;

namespace SmartHealthcare.Application.Validators;

public class UpdateDoctorRequestValidator : AbstractValidator<UpdateDoctorRequest>
{
    public UpdateDoctorRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(50);
        RuleFor(x => x.MedicalSpecialty).NotEmpty().MaximumLength(50);
        RuleFor(x => x.ConsultationFee).GreaterThanOrEqualTo(0);
        RuleFor(x => x.OfficeAddress).NotEmpty().MaximumLength(200);
    }
}
