namespace SmartHealthcare.Application.DTOs.Doctor;

public record DoctorQuery(
    string? Specialty = null,
    string? SearchTerm = null,
    bool? IsActive = null,
    int Page = 1,
    int PageSize = 10,
    string? SortBy = null,
    string? SortOrder = "asc"
);
