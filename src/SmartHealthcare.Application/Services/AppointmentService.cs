using AutoMapper;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs.Appointment;
using SmartHealthcare.Application.DTOs.Common;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Application.Services;

public class AppointmentService : IAppointmentService
{
    private readonly IAppointmentRepository _appointmentRepository;
    private readonly IPatientRepository _patientRepository;
    private readonly IDoctorRepository _doctorRepository;
    private readonly IIdentityService _identityService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public AppointmentService(
        IAppointmentRepository appointmentRepository,
        IPatientRepository patientRepository,
        IDoctorRepository doctorRepository,
        IIdentityService identityService,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _appointmentRepository = appointmentRepository;
        _patientRepository = patientRepository;
        _doctorRepository = doctorRepository;
        _identityService = identityService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PagedResult<AppointmentResponse>> GetPagedAppointmentsAsync(
        AppointmentQuery query,
        CancellationToken cancellationToken = default)
    {
        int pageNumber = query.Page > 0 ? query.Page : 1;
        int size = query.PageSize > 0 ? query.PageSize : 10;

        var (items, totalCount) = await _appointmentRepository.GetPagedAppointmentsAsync(query, cancellationToken);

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

            return new AppointmentResponse(
                a.Id,
                a.PatientId,
                patientName,
                a.DoctorId,
                doctorName,
                a.AppointmentStartUtc,
                a.AppointmentEndUtc,
                a.Status.ToString(),
                a.ReasonForVisit,
                a.CancellationReason);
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

        return new AppointmentResponse(
            appointment.Id,
            appointment.PatientId,
            patientName,
            appointment.DoctorId,
            doctorName,
            appointment.AppointmentStartUtc,
            appointment.AppointmentEndUtc,
            appointment.Status.ToString(),
            appointment.ReasonForVisit,
            appointment.CancellationReason);
    }

    public async Task<AppointmentResponse> BookAppointmentAsync(
        BookAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetByIdAsync(request.PatientId, cancellationToken);
        if (patient is null)
        {
            throw new NotFoundException("Patient", request.PatientId);
        }

        var doctor = await _doctorRepository.GetWithDetailsAsync(request.DoctorId, cancellationToken);
        if (doctor is null)
        {
            throw new NotFoundException("Doctor", request.DoctorId);
        }

        // Check for overlapping appointments
        var existingAppointments = await _appointmentRepository.GetDoctorAppointmentsForDateAsync(
            request.DoctorId, request.StartTimeUtc, cancellationToken);

        bool isOverlapping = existingAppointments.Any(a =>
            a.AppointmentStartUtc < request.EndTimeUtc && request.StartTimeUtc < a.AppointmentEndUtc);

        if (isOverlapping)
        {
            throw new DomainException("The selected doctor already has an appointment scheduled at this time.");
        }

        var appointment = new Appointment(
            request.PatientId,
            request.DoctorId,
            request.StartTimeUtc,
            request.EndTimeUtc,
            request.ReasonForVisit
        );

        await _appointmentRepository.AddAsync(appointment, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var pUser = await _identityService.GetUserDetailsAsync(patient.UserId, cancellationToken);
        var dUser = await _identityService.GetUserDetailsAsync(doctor.UserId, cancellationToken);

        return new AppointmentResponse(
            appointment.Id,
            appointment.PatientId,
            pUser?.FullName ?? "Unknown Patient",
            appointment.DoctorId,
            dUser != null ? $"Dr. {dUser.FullName}".Trim() : "Unknown Doctor",
            appointment.AppointmentStartUtc,
            appointment.AppointmentEndUtc,
            appointment.Status.ToString(),
            appointment.ReasonForVisit,
            appointment.CancellationReason);
    }

    public async Task<bool> CancelAppointmentAsync(
        Guid id,
        string reason,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _appointmentRepository.GetByIdAsync(id, cancellationToken);
        if (appointment is null)
        {
            return false;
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
        var appointment = await _appointmentRepository.GetByIdAsync(id, cancellationToken);
        if (appointment is null)
        {
            return false;
        }

        appointment.Complete();
        _appointmentRepository.Update(appointment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
