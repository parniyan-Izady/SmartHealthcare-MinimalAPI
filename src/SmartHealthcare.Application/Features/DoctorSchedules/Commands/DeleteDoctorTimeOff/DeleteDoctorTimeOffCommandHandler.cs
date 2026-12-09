using Microsoft.Extensions.Logging;
using SmartHealthcare.Application.Common.CQRS;
using SmartHealthcare.Application.Common.Exceptions;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Application.Features.DoctorSchedules.Commands.DeleteDoctorTimeOff;

public class DeleteDoctorTimeOffCommandHandler : ICommandHandler<DeleteDoctorTimeOffCommand, bool>
{
    private readonly IDoctorRepository _doctorRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<DeleteDoctorTimeOffCommandHandler> _logger;

    public DeleteDoctorTimeOffCommandHandler(
        IDoctorRepository doctorRepository,
        ICurrentUserService currentUserService,
        ILogger<DeleteDoctorTimeOffCommandHandler> logger)
    {
        _doctorRepository = doctorRepository;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<bool> Handle(DeleteDoctorTimeOffCommand request, CancellationToken cancellationToken)
    {
        var doctor = await _doctorRepository.GetWithSchedulesAndTimeOffsAsync(request.DoctorId, cancellationToken);
        var currentUserId = _currentUserService.UserId;
        var isStaff = _currentUserService.IsInRole(UserRole.SuperAdmin, UserRole.Admin);

        if (doctor is null)
        {
            _logger.LogInformation("Doctor with ID {DoctorId} was not found in the database. Requested by User {UserId}.",
                request.DoctorId, currentUserId);
            throw new DoctorNotFoundException(request.DoctorId);
        }

        var isOwnerDoctor = currentUserId.HasValue && doctor.IdentityUserId == currentUserId.Value;
        if (!isStaff && !isOwnerDoctor)
        {
            _logger.LogWarning(
                "[SECURITY_MASK: 403->404] Actual violation was FORBIDDEN (403), masked as NOT FOUND (404). User {UserId} attempted to delete time-off for Doctor {DoctorId} (Owned by {OwnerIdentityId}) without authorization.",
                currentUserId, doctor.Id, doctor.IdentityUserId);

            throw new DoctorNotFoundException(request.DoctorId);
        }

        var removed = doctor.RemoveTimeOff(request.TimeOffId);
        if (removed)
        {
            _doctorRepository.Update(doctor);
        }

        return removed;
    }
}
