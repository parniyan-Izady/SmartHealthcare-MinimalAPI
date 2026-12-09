using Microsoft.Extensions.Logging;
using SmartHealthcare.Application.Common.Events;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Events.Appointments;

namespace SmartHealthcare.Application.Common.EventHandlers;

public class AppointmentBookedEventHandler : DomainEventHandler<AppointmentBookedEvent>
{
    private readonly ILogger<AppointmentBookedEventHandler> _logger;
    private readonly INotificationSender _notificationSender;
    private readonly IPatientRepository _patientRepository;

    public AppointmentBookedEventHandler(
        ILogger<AppointmentBookedEventHandler> logger,
        INotificationSender notificationSender,
        IPatientRepository patientRepository)
    {
        _logger = logger;
        _notificationSender = notificationSender;
        _patientRepository = patientRepository;
    }

    public override async Task Handle(AppointmentBookedEvent domainEvent, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Appointment booked: AppointmentId {AppointmentId}, PatientId {PatientId}, DoctorId {DoctorId}, StartUtc {StartUtc}",
            domainEvent.AppointmentId,
            domainEvent.PatientId,
            domainEvent.DoctorId,
            domainEvent.StartUtc);

        try
        {
            var patient = await _patientRepository.GetByIdAsync(domainEvent.PatientId, cancellationToken);
            if (patient is not null)
            {
                await _notificationSender.SendAsync(new NotificationMessage(
                    patient.Email.Value,
                    "Appointment Confirmation - SmartHealthcare",
                    $"<p>Dear {patient.FirstName} {patient.LastName},</p><p>Your appointment is confirmed for <strong>{domainEvent.StartUtc:yyyy-MM-dd HH:mm} UTC</strong>.</p>"),
                    cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send booking notification for AppointmentId {AppointmentId}.", domainEvent.AppointmentId);
        }
    }
}
