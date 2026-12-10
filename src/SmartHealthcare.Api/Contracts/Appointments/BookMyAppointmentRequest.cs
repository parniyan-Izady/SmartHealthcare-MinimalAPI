namespace SmartHealthcare.Api.Contracts.Appointments;

public sealed record BookMyAppointmentRequest(
    Guid DoctorId,
    DateTime StartTimeUtc,
    string? ReasonForVisit);
