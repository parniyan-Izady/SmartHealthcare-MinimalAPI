using SmartHealthcare.Application.DTOs.Appointment;
using SmartHealthcare.Application.DTOs.Common;

namespace SmartHealthcare.Application.Services;

public interface IAppointmentService
{
    Task<PagedResult<AppointmentResponse>> GetPagedAppointmentsAsync(
        AppointmentQuery query,
        CancellationToken cancellationToken = default);

    Task<AppointmentResponse?> GetAppointmentByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<AppointmentResponse> BookAppointmentAsync(
        BookAppointmentRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> CancelAppointmentAsync(
        Guid id,
        string reason,
        CancellationToken cancellationToken = default);

    Task<bool> CompleteAppointmentAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
