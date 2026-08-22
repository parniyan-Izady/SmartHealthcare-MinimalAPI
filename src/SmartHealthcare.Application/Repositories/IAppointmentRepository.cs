using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs.Appointment;
using SmartHealthcare.Domain.Entities;

namespace SmartHealthcare.Application.Repositories;

public interface IAppointmentRepository : IGenericRepository<Appointment>
{
    Task<IReadOnlyList<Appointment>> GetDoctorAppointmentsForDateAsync(Guid doctorId, DateTime dateUtc, CancellationToken cancellationToken = default);
    Task<Appointment?> GetWithDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Appointment> Items, int TotalCount)> GetPagedAppointmentsAsync(
        AppointmentQuery query,
        CancellationToken cancellationToken = default);
}
