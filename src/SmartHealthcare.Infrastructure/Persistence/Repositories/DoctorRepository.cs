using Microsoft.EntityFrameworkCore;
using SmartHealthcare.Application.DTOs.Doctor;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Infrastructure.Persistence.DbContext;

namespace SmartHealthcare.Infrastructure.Persistence.Repositories;

public class DoctorRepository : GenericRepository<Doctor>, IDoctorRepository
{
    public DoctorRepository(ApplicationDbContext dbContext) : base(dbContext) { }

    public async Task<Doctor?> GetByLicenseNumberAsync(string licenseNumber, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Doctors
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.MedicalLicenseNumber == licenseNumber && !d.IsDeleted, cancellationToken);
    }

    public async Task<Doctor?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Doctors
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.UserId == userId && !d.IsDeleted, cancellationToken);
    }

    public async Task<Doctor?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Doctors
            .Include(d => d.User)
            .Include(d => d.Appointments)
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted, cancellationToken);
    }

    public async Task<IReadOnlyList<Doctor>> SearchBySpecialtyAsync(string specialty, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Doctors
            .Include(d => d.User)
            .Where(d => d.MedicalSpecialty.ToLower().Contains(specialty.ToLower()) && !d.IsDeleted)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Doctor> Items, int TotalCount)> GetPagedDoctorsAsync(
        DoctorQuery query,
        CancellationToken cancellationToken = default)
    {
        var dbQuery = _dbContext.Doctors
            .Include(d => d.User)
            .Where(d => !d.IsDeleted);

        if (!string.IsNullOrWhiteSpace(query.Specialty))
        {
            dbQuery = dbQuery.Where(d => d.MedicalSpecialty.ToLower().Contains(query.Specialty.ToLower()));
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.ToLower();
            dbQuery = dbQuery.Where(d =>
                d.User.FirstName.ToLower().Contains(term) ||
                d.User.LastName.ToLower().Contains(term) ||
                d.MedicalSpecialty.ToLower().Contains(term) ||
                d.MedicalLicenseNumber.ToLower().Contains(term));
        }

        if (query.IsActive.HasValue)
        {
            dbQuery = dbQuery.Where(d => d.User.IsActive == query.IsActive.Value);
        }

        bool isDescending = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);

        dbQuery = (query.SortBy?.ToLower()) switch
        {
            "firstname" => isDescending ? dbQuery.OrderByDescending(d => d.User.FirstName) : dbQuery.OrderBy(d => d.User.FirstName),
            "specialty" => isDescending ? dbQuery.OrderByDescending(d => d.MedicalSpecialty) : dbQuery.OrderBy(d => d.MedicalSpecialty),
            "consultationfee" => isDescending ? dbQuery.OrderByDescending(d => d.ConsultationFee) : dbQuery.OrderBy(d => d.ConsultationFee),
            _ => isDescending ? dbQuery.OrderByDescending(d => d.User.LastName) : dbQuery.OrderBy(d => d.User.LastName),
        };

        int pageNumber = query.Page > 0 ? query.Page : 1;
        int size = query.PageSize > 0 ? query.PageSize : 10;

        var totalCount = await dbQuery.CountAsync(cancellationToken);
        var items = await dbQuery
            .Skip((pageNumber - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
