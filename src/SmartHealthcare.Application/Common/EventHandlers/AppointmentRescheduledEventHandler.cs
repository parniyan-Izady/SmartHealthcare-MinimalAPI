using Microsoft.Extensions.Logging;
using SmartHealthcare.Application.Common.Events;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Events.Appointments;

namespace SmartHealthcare.Application.Common.EventHandlers;

public class AppointmentRescheduledEventHandler : DomainEventHandler<AppointmentRescheduledEvent>
{
    private readonly ILogger<AppointmentRescheduledEventHandler> _logger;
    private readonly INotificationSender _notificationSender;
    private readonly IPatientRepository _patientRepository;

    public AppointmentRescheduledEventHandler(
        ILogger<AppointmentRescheduledEventHandler> logger,
        INotificationSender notificationSender,
        IPatientRepository patientRepository)
    {
        _logger = logger;
        _notificationSender = notificationSender;
        _patientRepository = patientRepository;
    }

    public override async Task Handle(AppointmentRescheduledEvent domainEvent, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Appointment rescheduled: AppointmentId {AppointmentId}, NewStartUtc {NewStartUtc}",
            domainEvent.AppointmentId,
            domainEvent.NewStartUtc);

        try
        {
            var patient = await _patientRepository.GetByIdAsync(domainEvent.PatientId, cancellationToken);
            if (patient is not null)
            {
                await _notificationSender.SendAsync(new NotificationMessage(
                    patient.Email.Value,
                    "Appointment Rescheduled - SmartHealthcare",
                    $"<p>Dear {patient.FirstName} {patient.LastName},</p><p>Your appointment has been rescheduled to <strong>{domainEvent.NewStartUtc:yyyy-MM-dd HH:mm} UTC</strong>.</p>"),
                    cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send reschedule notification for AppointmentId {AppointmentId}.", domainEvent.AppointmentId);
        }
    }
}
