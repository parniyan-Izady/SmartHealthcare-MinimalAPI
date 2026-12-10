namespace SmartHealthcare.Api.Contracts.Doctors;

public sealed record DoctorFilterParams(
    string? Specialty = null,
    string? SearchTerm = null,
    bool? IsActive = null,
    int? Page = 1,
    int? PageSize = 10,
    string? SortBy = "LastName",
    string? SortOrder = "asc");
