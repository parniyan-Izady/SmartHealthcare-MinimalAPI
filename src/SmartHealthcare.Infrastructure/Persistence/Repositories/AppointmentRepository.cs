using Microsoft.EntityFrameworkCore;
using SmartHealthcare.Application.DTOs.Appointment;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Domain.Enums;
using SmartHealthcare.Infrastructure.Persistence.DbContext;

namespace SmartHealthcare.Infrastructure.Persistence.Repositories;

public class AppointmentRepository : GenericRepository<Appointment>, IAppointmentRepository
{
    public AppointmentRepository(ApplicationDbContext dbContext) : base(dbContext) { }

    public async Task<IReadOnlyList<Appointment>> GetDoctorAppointmentsForDateAsync(Guid doctorId, DateTime dateUtc, CancellationToken cancellationToken = default)
    {
        var startOfDay = dateUtc.Date;
        var endOfDay = startOfDay.AddDays(1);

        return await _dbContext.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Where(a => a.DoctorId == doctorId &&
                        a.AppointmentStartUtc >= startOfDay &&
                        a.AppointmentStartUtc < endOfDay &&
                        !a.IsDeleted)
            .OrderBy(a => a.AppointmentStartUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<Appointment?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted, cancellationToken);
    }

    public async Task<(IReadOnlyList<Appointment> Items, int TotalCount)> GetPagedAppointmentsAsync(
        AppointmentQuery query,
        CancellationToken cancellationToken = default)
    {
        var dbQuery = _dbContext.Appointments
            .Include(a => a.Patient).ThenInclude(p => p.User)
            .Include(a => a.Doctor).ThenInclude(d => d.User)
            .Where(a => !a.IsDeleted);

        if (query.DoctorId.HasValue)
        {
            dbQuery = dbQuery.Where(a => a.DoctorId == query.DoctorId.Value);
        }

        if (query.PatientId.HasValue)
        {
            dbQuery = dbQuery.Where(a => a.PatientId == query.PatientId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<AppointmentStatus>(query.Status, true, out var parsedStatus))
        {
            dbQuery = dbQuery.Where(a => a.Status == parsedStatus);
        }

        if (query.FromDateUtc.HasValue)
        {
            dbQuery = dbQuery.Where(a => a.AppointmentStartUtc >= query.FromDateUtc.Value);
        }

        if (query.ToDateUtc.HasValue)
        {
            dbQuery = dbQuery.Where(a => a.AppointmentEndUtc <= query.ToDateUtc.Value);
        }

        bool isDescending = string.Equals(query.SortOrder, "desc", StringComparison.OrdinalIgnoreCase);

        dbQuery = (query.SortBy?.ToLower()) switch
        {
            "status" => isDescending ? dbQuery.OrderByDescending(a => a.Status) : dbQuery.OrderBy(a => a.Status),
            "doctor" => isDescending ? dbQuery.OrderByDescending(a => a.Doctor.User.LastName) : dbQuery.OrderBy(a => a.Doctor.User.LastName),
            "patient" => isDescending ? dbQuery.OrderByDescending(a => a.Patient.User.LastName) : dbQuery.OrderBy(a => a.Patient.User.LastName),
            _ => isDescending ? dbQuery.OrderByDescending(a => a.AppointmentStartUtc) : dbQuery.OrderBy(a => a.AppointmentStartUtc),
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
