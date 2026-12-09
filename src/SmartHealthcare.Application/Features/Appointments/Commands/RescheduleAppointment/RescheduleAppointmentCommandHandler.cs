using Microsoft.Extensions.Logging;
using SmartHealthcare.Application.Common.CQRS;
using SmartHealthcare.Application.Common.Exceptions;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Mappings;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Enums;
using SmartHealthcare.Domain.Exceptions;
using SmartHealthcare.Domain.ValueObjects;

namespace SmartHealthcare.Application.Features.Appointments.Commands.RescheduleAppointment;

public class RescheduleAppointmentCommandHandler : ICommandHandler<RescheduleAppointmentCommand, AppointmentResponse?>
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IDoctorRepository _doctorRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<RescheduleAppointmentCommandHandler> _logger;

    public RescheduleAppointmentCommandHandler(
        IAppointmentRepository appointmentRepository,
        IDoctorRepository doctorRepository,
        ICurrentUserService currentUserService,
        ILogger<RescheduleAppointmentCommandHandler> logger)
    {
        _appointmentRepository = appointmentRepository;
        _doctorRepository = doctorRepository;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<AppointmentResponse?> Handle(RescheduleAppointmentCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;
        var appointment = await _appointmentRepository.GetWithDetailsAsync(request.Id, cancellationToken);
        if (appointment is null)
        {
            _logger.LogInformation("Appointment with ID {AppointmentId} was not found. Requested by User {UserId}.",
                request.Id, currentUserId);
            return null;
        }

        var isAdminOrStaff = _currentUserService.IsInRole(UserRole.SuperAdmin, UserRole.Admin, UserRole.Receptionist);
        var isAssignedDoctor = _currentUserService.DoctorId.HasValue && appointment.DoctorId == _currentUserService.DoctorId.Value;
        var isOwnerPatient = _currentUserService.PatientId.HasValue && appointment.PatientId == _currentUserService.PatientId.Value;

        if (!isAdminOrStaff && !isAssignedDoctor && !isOwnerPatient)
        {
            _logger.LogWarning(
                "[SECURITY_MASK: 403->404] Actual violation was FORBIDDEN (403), masked as NOT FOUND (return null). User {UserId} attempted to reschedule Appointment {AppointmentId} without authorization.",
                currentUserId, appointment.Id);
            return null;
        }

        var doctor = await _doctorRepository.GetWithSchedulesAndTimeOffsAsync(appointment.DoctorId, cancellationToken)
            ?? throw new DoctorNotFoundException(appointment.DoctorId);

        var newEndTimeUtc = doctor.CalculateAppointmentEndTime(request.NewStartTimeUtc);
        doctor.ValidateAvailability(request.NewStartTimeUtc, newEndTimeUtc);

        var existingAppointments = await _appointmentRepository.GetDoctorAppointmentsForDateAsync(
            appointment.DoctorId, request.NewStartTimeUtc, cancellationToken);

        var isOverlapping = existingAppointments.Any(a =>
            a.Id != appointment.Id &&
            a.Status != AppointmentStatus.Cancelled &&
            a.AppointmentStartUtc < newEndTimeUtc &&
            request.NewStartTimeUtc < a.AppointmentEndUtc);

        if (isOverlapping)
        {
            throw new DoctorScheduleConflictException(appointment.DoctorId, request.NewStartTimeUtc, newEndTimeUtc);
        }

        appointment.Reschedule(new DateTimeRange(request.NewStartTimeUtc, newEndTimeUtc));
        _appointmentRepository.Update(appointment);

        return appointment.ToResponse();
    }
}
