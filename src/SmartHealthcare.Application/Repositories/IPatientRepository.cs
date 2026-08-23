using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs.Patient;
using SmartHealthcare.Domain.Entities;

namespace SmartHealthcare.Application.Repositories;

public interface IPatientRepository : IGenericRepository<Patient>
{
    Task<Patient?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Patient?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Patient>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);
    Task<Patient?> GetByNationalCodeAsync(string nationalCode, CancellationToken cancellationToken = default);
    Task<Patient?> GetWithAppointmentsAsync(Guid patientId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PatientReportResponse>> GetPatientReportsAsync(CancellationToken cancellationToken = default);
}
