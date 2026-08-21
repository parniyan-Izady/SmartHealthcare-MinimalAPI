using FluentValidation;
using SmartHealthcare.Application.DTOs.Appointment;

namespace SmartHealthcare.Application.Validators;

public class CompleteAppointmentRequestValidator : AbstractValidator<CompleteAppointmentRequest>
{
    public CompleteAppointmentRequestValidator()
    {
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}
