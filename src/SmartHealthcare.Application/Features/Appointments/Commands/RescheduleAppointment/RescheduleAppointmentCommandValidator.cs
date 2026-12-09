using FluentValidation;

namespace SmartHealthcare.Application.Features.Appointments.Commands.RescheduleAppointment;

public class RescheduleAppointmentCommandValidator : AbstractValidator<RescheduleAppointmentCommand>
{
    public RescheduleAppointmentCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Appointment ID is required.");

        RuleFor(x => x.NewStartTimeUtc)
            .NotEmpty().WithMessage("New start time is required.")
            .Must(x => x > DateTime.UtcNow.AddMinutes(-5))
            .WithMessage("New start time must be in the future.");
    }
}
