using SmartHealthcare.Application.DTOs.Patient;

namespace SmartHealthcare.Application.Services;

public interface IPatientService
{
    Task<PatientResponse> CreatePatientAsync(CreatePatientRequest request, CancellationToken cancellationToken = default);
    Task<PatientResponse?> GetPatientByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PatientResponse?> GetPatientByNationalCodeAsync(string nationalCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PatientResponse>> GetAllPatientsAsync(CancellationToken cancellationToken = default);
    Task<PatientResponse?> UpdatePatientAsync(Guid id, UpdatePatientRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeletePatientAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PatientReportResponse>> GetAdoPatientReportAsync(CancellationToken cancellationToken = default);
}
