using SmartHealthcare.Application.DTOs.Patient;

namespace SmartHealthcare.Application.Services;

public interface IPatientReportService
{
    Task<IReadOnlyList<PatientReportDto>> GetHighPerformancePatientReportAsync(CancellationToken cancellationToken = default);
}
