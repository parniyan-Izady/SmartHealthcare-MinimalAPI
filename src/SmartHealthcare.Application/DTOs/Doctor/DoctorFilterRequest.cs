namespace SmartHealthcare.Application.DTOs.Doctor;

public record DoctorFilterRequest(
    string? Specialty = null,
    string? SearchTerm = null,
    bool? IsActive = null,
    int Page = 1,
    int PageSize = 10,
    string? SortBy = "LastName",
    string? SortOrder = "asc"
);
