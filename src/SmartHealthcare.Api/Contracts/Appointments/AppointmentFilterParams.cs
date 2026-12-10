namespace SmartHealthcare.Api.Contracts.Appointments;

public sealed record AppointmentFilterParams(
    Guid? DoctorId = null,
    Guid? PatientId = null,
    string? Status = null,
    DateTime? FromDateUtc = null,
    DateTime? ToDateUtc = null,
    int? Page = 1,
    int? PageSize = 10,
    string? SortBy = "StartUtc",
    string? SortOrder = "asc");
