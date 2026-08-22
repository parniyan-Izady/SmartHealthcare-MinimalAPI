using SmartHealthcare.Application.DTOs.Patient;

namespace SmartHealthcare.Application.Services;

public interface IPatientReportService
{
    Task<IReadOnlyList<PatientReportResponse>> GetHighPerformancePatientReportAsync(CancellationToken cancellationToken = default);
}
