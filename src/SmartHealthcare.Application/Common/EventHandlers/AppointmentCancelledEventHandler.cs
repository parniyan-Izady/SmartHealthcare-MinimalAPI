using Microsoft.Extensions.Logging;
using SmartHealthcare.Application.Common.Events;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Events.Appointments;

namespace SmartHealthcare.Application.Common.EventHandlers;

public class AppointmentCancelledEventHandler : DomainEventHandler<AppointmentCancelledEvent>
{
    private readonly ILogger<AppointmentCancelledEventHandler> _logger;
    private readonly INotificationSender _notificationSender;
    private readonly IPatientRepository _patientRepository;

    public AppointmentCancelledEventHandler(
        ILogger<AppointmentCancelledEventHandler> logger,
        INotificationSender notificationSender,
        IPatientRepository patientRepository)
    {
        _logger = logger;
        _notificationSender = notificationSender;
        _patientRepository = patientRepository;
    }

    public override async Task Handle(AppointmentCancelledEvent domainEvent, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Appointment cancelled: AppointmentId {AppointmentId}, Reason {Reason}",
            domainEvent.AppointmentId,
            domainEvent.Reason);

        try
        {
            var patient = await _patientRepository.GetByIdAsync(domainEvent.PatientId, cancellationToken);
            if (patient is not null)
            {
                await _notificationSender.SendAsync(new NotificationMessage(
                    patient.Email.Value,
                    "Appointment Cancelled - SmartHealthcare",
                    $"<p>Dear {patient.FirstName} {patient.LastName},</p><p>Your appointment (ID: {domainEvent.AppointmentId}) has been cancelled. Reason: {domainEvent.Reason}</p>"),
                    cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send cancellation notification for AppointmentId {AppointmentId}.", domainEvent.AppointmentId);
        }
    }
}
