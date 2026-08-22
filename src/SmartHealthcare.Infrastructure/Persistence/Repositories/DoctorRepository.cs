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
            .FirstOrDefaultAsync(d => d.MedicalLicenseNumber == licenseNumber && !d.IsDeleted, cancellationToken);
    }

    public async Task<Doctor?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Doctors
            .FirstOrDefaultAsync(d => d.UserId == userId && !d.IsDeleted, cancellationToken);
    }

    public async Task<Doctor?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Doctors
            .Include(d => d.Appointments)
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted, cancellationToken);
    }

    public async Task<IReadOnlyList<Doctor>> SearchBySpecialtyAsync(string specialty, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Doctors
            .Where(d => d.MedicalSpecialty.ToLower().Contains(specialty.ToLower()) && !d.IsDeleted)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Doctor> Items, int TotalCount)> GetPagedDoctorsAsync(
        DoctorQuery query,
        CancellationToken cancellationToken = default)
    {
        var joinedQuery = from doctor in _dbContext.Doctors.Where(d => !d.IsDeleted)
                          join user in _dbContext.Users on doctor.UserId equals user.Id
                          select new { Doctor = doctor, User = user };

        if (!string.IsNullOrWhiteSpace(query.Specialty))
        {
            var specialty = query.Specialty.ToLower();
            joinedQuery = joinedQuery.Where(x => x.Doctor.MedicalSpecialty.ToLower().Contains(specialty));
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.ToLower();
            joinedQuery = joinedQuery.Where(x =>
                x.User.FirstName.ToLower().Contains(term) ||
                x.User.LastName.ToLower().Contains(term) ||
                x.Doctor.MedicalSpecialty.ToLower().Contains(term) ||
                x.Doctor.MedicalLicenseNumber.ToLower().Contains(term));
        }

        if (query.IsActive.HasValue)
        {
            joinedQuery = joinedQuery.Where(x => x.User.IsActive == query.IsActive.Value);
        }

        bool isDescending = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);

        joinedQuery = (query.SortBy?.ToLower()) switch
        {
            "firstname" => isDescending ? joinedQuery.OrderByDescending(x => x.User.FirstName) : joinedQuery.OrderBy(x => x.User.FirstName),
            "specialty" => isDescending ? joinedQuery.OrderByDescending(x => x.Doctor.MedicalSpecialty) : joinedQuery.OrderBy(x => x.Doctor.MedicalSpecialty),
            "consultationfee" => isDescending ? joinedQuery.OrderByDescending(x => x.Doctor.ConsultationFee) : joinedQuery.OrderBy(x => x.Doctor.ConsultationFee),
            _ => isDescending ? joinedQuery.OrderByDescending(x => x.User.LastName) : joinedQuery.OrderBy(x => x.User.LastName),
        };

        int pageNumber = query.Page > 0 ? query.Page : 1;
        int size = query.PageSize > 0 ? query.PageSize : 10;

        var totalCount = await joinedQuery.CountAsync(cancellationToken);
        var items = await joinedQuery
            .Skip((pageNumber - 1) * size)
            .Take(size)
            .Select(x => x.Doctor)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }
}
