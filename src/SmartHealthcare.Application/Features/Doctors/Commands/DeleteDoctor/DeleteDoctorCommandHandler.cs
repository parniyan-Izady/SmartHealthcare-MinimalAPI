using SmartHealthcare.Application.Common.CQRS;
using SmartHealthcare.Application.Common.Exceptions;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Application.Features.Doctors.Commands.DeleteDoctor;

public class DeleteDoctorCommandHandler : ICommandHandler<DeleteDoctorCommand, bool>
{
    private readonly IDoctorRepository _doctorRepository;
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IIdentityService _identityService;
    private readonly ICurrentUserService _currentUserService;

    public DeleteDoctorCommandHandler(
        IDoctorRepository doctorRepository,
        IAppointmentRepository appointmentRepository,
        IIdentityService identityService,
        ICurrentUserService currentUserService)
    {
        _doctorRepository = doctorRepository;
        _appointmentRepository = appointmentRepository;
        _identityService = identityService;
        _currentUserService = currentUserService;
    }

    public async Task<bool> Handle(DeleteDoctorCommand request, CancellationToken cancellationToken)
    {
        if (!_currentUserService.IsInRole(UserRole.SuperAdmin, UserRole.Admin))
        {
            throw new ForbiddenAccessException();
        }

        var doctor = await _doctorRepository.GetByIdAsync(request.Id, cancellationToken);
        if (doctor is null)
        {
            return false;
        }

        doctor.MarkDeleted();
        _doctorRepository.Update(doctor);

        var (futureAppointments, _) = await _appointmentRepository.GetPagedAppointmentsAsync(
            doctorId: doctor.Id,
            patientId: null,
            status: nameof(AppointmentStatus.Scheduled),
            fromDateUtc: DateTime.UtcNow,
            toDateUtc: null,
            page: 1,
            pageSize: 1000,
            sortBy: null,
            sortOrder: null,
            cancellationToken: cancellationToken);

        foreach (var appt in futureAppointments)
        {
            appt.MarkNeedsRescheduling("Doctor is no longer available; appointment needs rescheduling or cancellation.");
            _appointmentRepository.Update(appt);
        }

        var user = await _identityService.GetUserByIdAsync(doctor.IdentityUserId, cancellationToken);
        if (user is { IsActive: true })
        {
            await _identityService.ToggleUserStatusAsync(doctor.IdentityUserId, cancellationToken);
        }

        return true;
    }
}
