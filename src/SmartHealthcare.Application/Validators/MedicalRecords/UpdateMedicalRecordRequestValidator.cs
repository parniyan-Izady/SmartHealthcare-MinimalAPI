using FluentValidation;
using SmartHealthcare.Application.DTOs.MedicalRecord;

namespace SmartHealthcare.Application.Validators;

public class UpdateMedicalRecordRequestValidator : AbstractValidator<UpdateMedicalRecordRequest>
{
    public UpdateMedicalRecordRequestValidator()
    {
        RuleFor(x => x.Diagnosis).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PrescriptionNotes).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.TreatmentPlan).MaximumLength(1000);
    }
}
