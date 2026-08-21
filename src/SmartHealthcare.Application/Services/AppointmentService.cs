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
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public AppointmentService(
        IAppointmentRepository appointmentRepository,
        IPatientRepository patientRepository,
        IDoctorRepository doctorRepository,
        IUnitOfWork unitOfWork,
        IMapper mapper)
    {
        _appointmentRepository = appointmentRepository;
        _patientRepository = patientRepository;
        _doctorRepository = doctorRepository;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PagedResult<AppointmentResponse>> GetPagedAppointmentsAsync(
        Guid? doctorId,
        Guid? patientId,
        string? status,
        DateTime? fromDateUtc,
        DateTime? toDateUtc,
        int page,
        int pageSize,
        string? sortBy,
        string? sortOrder,
        CancellationToken cancellationToken = default)
    {
        int pageNumber = page > 0 ? page : 1;
        int size = pageSize > 0 ? pageSize : 10;

        var (items, totalCount) = await _appointmentRepository.GetPagedAppointmentsAsync(
            doctorId,
            patientId,
            status,
            fromDateUtc,
            toDateUtc,
            pageNumber,
            size,
            sortBy ?? "StartUtc",
            sortOrder ?? "asc",
            cancellationToken);

        var dtos = _mapper.Map<IReadOnlyList<AppointmentResponse>>(items);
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

        return _mapper.Map<AppointmentResponse>(appointment);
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

        // Fetch detailed appointment for mapping patient and doctor details
        var detailedAppointment = await _appointmentRepository.GetWithDetailsAsync(appointment.Id, cancellationToken) ?? appointment;

        return _mapper.Map<AppointmentResponse>(detailedAppointment);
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
