using FluentValidation;
using SmartHealthcare.Application.DTOs.Appointment;

namespace SmartHealthcare.Application.Validators;

public class CancelAppointmentRequestValidator : AbstractValidator<CancelAppointmentRequest>
{
    public CancelAppointmentRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(250);
    }
}
