using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs.Appointment;
using SmartHealthcare.Application.DTOs.Common;
using SmartHealthcare.Application.Mappings.Appointment;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Domain.Enums;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Application.Services;

public class AppointmentService : IAppointmentService
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly IDoctorRepository _doctorRepository;
    private readonly IIdentityService _identityService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public AppointmentService(
        IAppointmentRepository appointmentRepository,
        IPatientRepository patientRepository,
        IDoctorRepository doctorRepository,
        IIdentityService identityService,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _appointmentRepository = appointmentRepository;
        _patientRepository = patientRepository;
        _doctorRepository = doctorRepository;
        _identityService = identityService;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<AppointmentResponse>> GetPagedAppointmentsAsync(
        AppointmentQuery query,
        CancellationToken cancellationToken = default)
    {
        int pageNumber = query.Page > 0 ? query.Page : 1;
        int size = query.PageSize > 0 ? query.PageSize : 10;

        var effectiveQuery = query;

        if (_currentUserService.IsInRole(UserRole.Patient))
        {
            if (!_currentUserService.UserId.HasValue)
            {
                throw new ForbiddenException("Authenticated user context is required.");
            }

            var patient = await _patientRepository.GetByUserIdAsync(_currentUserService.UserId.Value, cancellationToken);
            if (patient is null)
            {
                return new PagedResult<AppointmentResponse>(Array.Empty<AppointmentResponse>(), 0, pageNumber, size);
            }

            effectiveQuery = query with { PatientId = patient.Id };
        }
        else if (_currentUserService.IsInRole(UserRole.Doctor))
        {
            if (!_currentUserService.UserId.HasValue)
            {
                throw new ForbiddenException("Authenticated user context is required.");
            }

            var doctor = await _doctorRepository.GetByUserIdAsync(_currentUserService.UserId.Value, cancellationToken);
            if (doctor is null)
            {
                return new PagedResult<AppointmentResponse>(Array.Empty<AppointmentResponse>(), 0, pageNumber, size);
            }

            effectiveQuery = query with { DoctorId = doctor.Id };
        }

        var (items, totalCount) = await _appointmentRepository.GetPagedAppointmentsAsync(effectiveQuery, cancellationToken);

        var userIds = items.Select(a => a.Patient?.UserId)
            .Concat(items.Select(a => a.Doctor?.UserId))
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct();

        var usersMap = await _identityService.GetUsersDetailsAsync(userIds, cancellationToken);

        var dtos = items.Select(a =>
        {
            string patientName = "Unknown Patient";
            if (a.Patient != null && usersMap.TryGetValue(a.Patient.UserId, out var pUser))
            {
                patientName = pUser.FullName;
            }

            string doctorName = "Unknown Doctor";
            if (a.Doctor != null && usersMap.TryGetValue(a.Doctor.UserId, out var dUser))
            {
                doctorName = $"Dr. {dUser.FullName}".Trim();
            }

            return a.ToResponse(patientName, doctorName);
        }).ToList();

        return new PagedResult<AppointmentResponse>(dtos, totalCount, pageNumber, size);
    }

    public async Task<AppointmentResponse?> GetAppointmentByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _appointmentRepository.GetWithDetailsAsync(id, cancellationToken);
        if (appointment is null)
        {
            return null;
        }

        if (_currentUserService.IsInRole(UserRole.Patient))
        {
            if (appointment.Patient == null || appointment.Patient.UserId != _currentUserService.UserId)
            {
                throw new ForbiddenException("You do not have permission to view another patient's appointment.");
            }
        }
        else if (_currentUserService.IsInRole(UserRole.Doctor))
        {
            if (appointment.Doctor == null || appointment.Doctor.UserId != _currentUserService.UserId)
            {
                throw new ForbiddenException("You do not have permission to view another doctor's appointment.");
            }
        }

        string patientName = "Unknown Patient";
        if (appointment.Patient != null)
        {
            var pUser = await _identityService.GetUserDetailsAsync(appointment.Patient.UserId, cancellationToken);
            if (pUser != null) patientName = pUser.FullName;
        }

        string doctorName = "Unknown Doctor";
        if (appointment.Doctor != null)
        {
            var dUser = await _identityService.GetUserDetailsAsync(appointment.Doctor.UserId, cancellationToken);
            if (dUser != null) doctorName = $"Dr. {dUser.FullName}".Trim();
        }

        return appointment.ToResponse(patientName, doctorName);
    }

    public async Task<AppointmentResponse> BookAppointmentAsync(
        BookAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var effectiveRequest = request;

        if (_currentUserService.IsInRole(UserRole.Patient))
        {
            if (!_currentUserService.UserId.HasValue)
            {
                throw new ForbiddenException("Authenticated user context is required.");
            }

            var currentPatient = await _patientRepository.GetByUserIdAsync(_currentUserService.UserId.Value, cancellationToken);
            if (currentPatient is null)
            {
                throw new NotFoundException(nameof(Patient), _currentUserService.UserId.Value);
            }

            // Enforce authenticated patient ID to prevent spoofing
            effectiveRequest = request with { PatientId = currentPatient.Id };
        }
        else if (_currentUserService.IsInRole(UserRole.Doctor))
        {
            throw new ForbiddenException("Doctors are not permitted to book patient appointments.");
        }

        var patient = await _patientRepository.GetByIdAsync(effectiveRequest.PatientId, cancellationToken);
        if (patient is null)
        {
            throw new NotFoundException("Patient", effectiveRequest.PatientId);
        }

        var doctor = await _doctorRepository.GetWithDetailsAsync(effectiveRequest.DoctorId, cancellationToken);
        if (doctor is null)
        {
            throw new NotFoundException("Doctor", effectiveRequest.DoctorId);
        }

        // Check for overlapping appointments
        var existingAppointments = await _appointmentRepository.GetDoctorAppointmentsForDateAsync(
            effectiveRequest.DoctorId, effectiveRequest.StartTimeUtc, cancellationToken);

        bool isOverlapping = existingAppointments.Any(a =>
            a.AppointmentStartUtc < effectiveRequest.EndTimeUtc && effectiveRequest.StartTimeUtc < a.AppointmentEndUtc);

        if (isOverlapping)
        {
            throw new DomainException("The selected doctor already has an appointment scheduled at this time.");
        }

        var appointment = new Appointment(
            effectiveRequest.PatientId,
            effectiveRequest.DoctorId,
            effectiveRequest.StartTimeUtc,
            effectiveRequest.EndTimeUtc,
            effectiveRequest.ReasonForVisit
        );

        await _appointmentRepository.AddAsync(appointment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var pUser = await _identityService.GetUserDetailsAsync(patient.UserId, cancellationToken);
        var dUser = await _identityService.GetUserDetailsAsync(doctor.UserId, cancellationToken);

        string patientName = pUser?.FullName ?? "Unknown Patient";
        string doctorName = dUser != null ? $"Dr. {dUser.FullName}".Trim() : "Unknown Doctor";

        return appointment.ToResponse(patientName, doctorName);
    }

    public async Task<bool> CancelAppointmentAsync(
        Guid id,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _appointmentRepository.GetWithDetailsAsync(id, cancellationToken);
        if (appointment is null)
        {
            return false;
        }

        if (_currentUserService.IsInRole(UserRole.Patient))
        {
            if (appointment.Patient == null || appointment.Patient.UserId != _currentUserService.UserId)
            {
                throw new ForbiddenException("You can only cancel your own appointments.");
            }
        }
        else if (_currentUserService.IsInRole(UserRole.Doctor))
        {
            if (appointment.Doctor == null || appointment.Doctor.UserId != _currentUserService.UserId)
            {
                throw new ForbiddenException("You cannot cancel another doctor's appointments.");
            }
        }

        appointment.Cancel(reason);
        _appointmentRepository.Update(appointment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> CompleteAppointmentAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _appointmentRepository.GetWithDetailsAsync(id, cancellationToken);
        if (appointment is null)
        {
            return false;
        }

        if (_currentUserService.IsInRole(UserRole.Doctor))
        {
            if (appointment.Doctor == null || appointment.Doctor.UserId != _currentUserService.UserId)
            {
                throw new ForbiddenException("You can only complete your own appointments.");
            }
        }
        else if (!_currentUserService.IsInRole(UserRole.Admin))
        {
            throw new ForbiddenException("Only the assigned doctor or an administrator can complete an appointment.");
        }

        appointment.Complete();
        _appointmentRepository.Update(appointment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
