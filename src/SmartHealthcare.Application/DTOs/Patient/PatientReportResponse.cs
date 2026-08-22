namespace SmartHealthcare.Application.DTOs.Patient;

public record PatientReportResponse(
    Guid PatientId,
    string FullName,
    string NationalCode,
    string PhoneNumber,
    int TotalAppointmentsCount,
    DateTime? LastAppointmentDateUtc
);
