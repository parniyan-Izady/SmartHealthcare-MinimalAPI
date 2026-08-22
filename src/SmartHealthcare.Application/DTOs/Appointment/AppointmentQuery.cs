namespace SmartHealthcare.Application.DTOs.Appointment;

public record AppointmentQuery(
    Guid? DoctorId = null,
    Guid? PatientId = null,
    string? Status = null,
    DateTime? FromDateUtc = null,
    DateTime? ToDateUtc = null,
    int Page = 1,
    int PageSize = 10,
    string? SortBy = null,
    string? SortOrder = "asc"
);
