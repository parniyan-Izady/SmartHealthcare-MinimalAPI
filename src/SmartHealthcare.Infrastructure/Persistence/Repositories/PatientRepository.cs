using Microsoft.EntityFrameworkCore;
using SmartHealthcare.Application.DTOs.Patient;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Infrastructure.Persistence.DbContext;

namespace SmartHealthcare.Infrastructure.Persistence.Repositories;

public class PatientRepository : GenericRepository<Patient>, IPatientRepository
{
    public PatientRepository(ApplicationDbContext dbContext) : base(dbContext) { }

    public async Task<Patient?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Patients
            .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, cancellationToken);
    }

    public async Task<Patient?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Patients
            .FirstOrDefaultAsync(p => p.UserId == userId && !p.IsDeleted, cancellationToken);
    }

    public async Task<IReadOnlyList<Patient>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Patients
            .Where(p => !p.IsDeleted)
            .ToListAsync(cancellationToken);
    }

    public async Task<Patient?> GetByNationalCodeAsync(string nationalCode, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Patients
            .FirstOrDefaultAsync(p => p.NationalCode == nationalCode && !p.IsDeleted, cancellationToken);
    }

    public async Task<Patient?> GetWithAppointmentsAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Patients
            .Include(p => p.Appointments)
            .FirstOrDefaultAsync(p => p.Id == patientId && !p.IsDeleted, cancellationToken);
    }

    public async Task<IReadOnlyList<PatientReportResponse>> GetPatientReportsAsync(CancellationToken cancellationToken = default)
    {
        var query = from p in _dbContext.Patients.AsNoTracking()
                    where !p.IsDeleted
                    join u in _dbContext.Users.AsNoTracking() on p.UserId equals u.Id
                    join a in _dbContext.Appointments.AsNoTracking() on p.Id equals a.PatientId into aptGroup
                    select new PatientReportResponse(
                        p.Id,
                        (u.FirstName + " " + u.LastName).Trim(),
                        p.NationalCode,
                        u.PhoneNumber ?? string.Empty,
                        aptGroup.Count(),
                        aptGroup.Max(a => (DateTime?)a.AppointmentStartUtc)
                    );

        return await query
            .OrderByDescending(r => r.TotalAppointmentsCount)
            .ToListAsync(cancellationToken);
    }
}
