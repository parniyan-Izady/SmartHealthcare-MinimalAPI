using AutoMapper;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs.Patient;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Domain.Enums;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Application.Services;

public class PatientService : IPatientService
{
    private readonly IPatientRepository _patientRepository;
    private readonly IIdentityService _identityService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IPatientReportService _patientReportService;

    public PatientService(
        IPatientRepository patientRepository,
        IIdentityService identityService,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IPatientReportService patientReportService)
    {
        _patientRepository = patientRepository;
        _identityService = identityService;
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _patientReportService = patientReportService;
    }

    public async Task<PatientResponse> CreatePatientAsync(
        CreatePatientRequest request,
        CancellationToken cancellationToken = default)
    {
        var existingPatient = await _patientRepository.GetByNationalCodeAsync(request.NationalCode, cancellationToken);
        if (existingPatient is not null)
        {
            throw new DomainException("A patient with this national code already exists.");
        }

        var emailExists = await _identityService.EmailExistsAsync(request.Email, cancellationToken);
        if (emailExists)
        {
            throw new DomainException($"Email '{request.Email}' is already registered.");
        }

        var (succeeded, userId, errors) = await _identityService.CreateUserAsync(
            request.Email,
            request.Password,
            request.FirstName,
            request.LastName,
            UserRole.Patient.ToString(),
            cancellationToken);

        if (!succeeded)
        {
            var errorMsg = string.Join(", ", errors);
            throw new DomainException($"Failed to create user account: {errorMsg}");
        }

        try
        {
            var patient = new Patient(
                userId,
                request.NationalCode,
                request.DateOfBirth,
                request.Gender,
                request.PhoneNumber,
                request.MedicalInsuranceNumber,
                request.BloodGroup);

            await _patientRepository.AddAsync(patient, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return new PatientResponse(
                patient.Id,
                patient.UserId,
                $"{request.FirstName} {request.LastName}".Trim(),
                request.Email,
                patient.NationalCode,
                patient.DateOfBirth,
                patient.Gender.ToString(),
                patient.PhoneNumber,
                patient.MedicalInsuranceNumber,
                patient.BloodGroup);
        }
        catch
        {
            await _identityService.DeleteUserAsync(userId, cancellationToken);
            throw;
        }
    }

    public async Task<PatientResponse?> GetPatientByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetWithDetailsAsync(id, cancellationToken);
        if (patient is null)
        {
            return null;
        }

        var user = await _identityService.GetUserDetailsAsync(patient.UserId, cancellationToken);

        return new PatientResponse(
            patient.Id,
            patient.UserId,
            user?.FullName ?? "Unknown",
            user?.Email ?? string.Empty,
            patient.NationalCode,
            patient.DateOfBirth,
            patient.Gender.ToString(),
            patient.PhoneNumber,
            patient.MedicalInsuranceNumber,
            patient.BloodGroup);
    }

    public async Task<PatientResponse?> GetPatientByNationalCodeAsync(string nationalCode, CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetByNationalCodeAsync(nationalCode, cancellationToken);
        if (patient is null)
        {
            return null;
        }

        var user = await _identityService.GetUserDetailsAsync(patient.UserId, cancellationToken);

        return new PatientResponse(
            patient.Id,
            patient.UserId,
            user?.FullName ?? "Unknown",
            user?.Email ?? string.Empty,
            patient.NationalCode,
            patient.DateOfBirth,
            patient.Gender.ToString(),
            patient.PhoneNumber,
            patient.MedicalInsuranceNumber,
            patient.BloodGroup);
    }

    public async Task<IReadOnlyList<PatientResponse>> GetAllPatientsAsync(CancellationToken cancellationToken = default)
    {
        var patients = await _patientRepository.GetAllWithDetailsAsync(cancellationToken);
        if (patients.Count == 0) return Array.Empty<PatientResponse>();

        var userIds = patients.Select(p => p.UserId).Distinct();
        var usersMap = await _identityService.GetUsersDetailsAsync(userIds, cancellationToken);

        return patients.Select(patient =>
        {
            usersMap.TryGetValue(patient.UserId, out var user);
            return new PatientResponse(
                patient.Id,
                patient.UserId,
                user?.FullName ?? "Unknown",
                user?.Email ?? string.Empty,
                patient.NationalCode,
                patient.DateOfBirth,
                patient.Gender.ToString(),
                patient.PhoneNumber,
                patient.MedicalInsuranceNumber,
                patient.BloodGroup);
        }).ToList();
    }

    public async Task<PatientResponse?> UpdatePatientAsync(
        Guid id,
        UpdatePatientRequest request,
        CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetWithDetailsAsync(id, cancellationToken);
        if (patient is null)
        {
            return null;
        }

        patient.UpdateContactInfo(request.PhoneNumber, request.MedicalInsuranceNumber);
        _patientRepository.Update(patient);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var user = await _identityService.GetUserDetailsAsync(patient.UserId, cancellationToken);

        return new PatientResponse(
            patient.Id,
            patient.UserId,
            user?.FullName ?? "Unknown",
            user?.Email ?? string.Empty,
            patient.NationalCode,
            patient.DateOfBirth,
            patient.Gender.ToString(),
            patient.PhoneNumber,
            patient.MedicalInsuranceNumber,
            patient.BloodGroup);
    }

    public async Task<bool> DeletePatientAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetWithDetailsAsync(id, cancellationToken);
        if (patient is null)
        {
            return false;
        }

        patient.MarkDeleted();
        await _identityService.SetUserActiveStatusAsync(patient.UserId, false, cancellationToken);

        _patientRepository.Update(patient);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<IReadOnlyList<PatientReportResponse>> GetAdoPatientReportAsync(CancellationToken cancellationToken = default)
    {
        return await _patientReportService.GetHighPerformancePatientReportAsync(cancellationToken);
    }
}
