namespace SmartHealthcare.Application.DTOs.Appointment;

public record BookAppointmentRequest(
    Guid PatientId,
    Guid DoctorId,
    DateTime StartTimeUtc,
    DateTime EndTimeUtc,
    string? ReasonForVisit
);
