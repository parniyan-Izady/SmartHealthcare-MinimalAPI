using SmartHealthcare.Application.DTOs.Common;
using SmartHealthcare.Application.DTOs.Doctor;

namespace SmartHealthcare.Application.Services;

public interface IDoctorService
{
    Task<PagedResult<DoctorResponse>> GetPagedDoctorsAsync(
        string? specialty,
        string? searchTerm,
        bool? isActive,
        int page,
        int pageSize,
        string? sortBy,
        string? sortOrder,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DoctorResponse>> SearchBySpecialtyAsync(
        string specialty,
        CancellationToken cancellationToken = default);

    Task<DoctorResponse?> GetDoctorByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<DoctorResponse> CreateDoctorAsync(
        CreateDoctorRequest request,
        CancellationToken cancellationToken = default);

    Task<DoctorResponse?> UpdateDoctorAsync(
        Guid id,
        UpdateDoctorRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteDoctorAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
