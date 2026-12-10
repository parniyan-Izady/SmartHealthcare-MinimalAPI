namespace SmartHealthcare.Api.Contracts.Appointments;

public sealed record BookAppointmentRequest(
    string PatientNationalCode,
    Guid DoctorId,
    DateTime StartTimeUtc,
    string? ReasonForVisit);
