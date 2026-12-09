using SmartHealthcare.Application.Common.CQRS;
using SmartHealthcare.Application.DTOs;

namespace SmartHealthcare.Application.Features.Appointments.Commands.RescheduleAppointment;

public record RescheduleAppointmentCommand(
    Guid Id,
    DateTime NewStartTimeUtc
) : ICommand<AppointmentResponse?>;
