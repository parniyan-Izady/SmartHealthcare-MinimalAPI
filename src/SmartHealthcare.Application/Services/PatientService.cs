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
    private readonly IUserRepository _userRepository;
    private readonly IIdentityService _identityService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IPatientReportService _patientReportService;

    public PatientService(
        IPatientRepository patientRepository,
        IUserRepository userRepository,
        IIdentityService identityService,
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IPatientReportService patientReportService)
    {
        _patientRepository = patientRepository;
        _userRepository = userRepository;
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

        var (succeeded, identityUserId, errors) = await _identityService.CreateIdentityUserAsync(
            request.Email,
            request.Password,
            cancellationToken);

        if (!succeeded)
        {
            var errorMsg = string.Join(", ", errors);
            throw new DomainException($"Failed to create user account: {errorMsg}");
        }

        try
        {
            var user = new User(request.FirstName, request.LastName, request.Email, UserRole.Patient, identityUserId);
            await _userRepository.AddAsync(user, cancellationToken);

            var patient = new Patient(
                user.Id,
                request.NationalCode,
                request.DateOfBirth,
                request.Gender,
                request.PhoneNumber,
                request.MedicalInsuranceNumber,
                request.BloodGroup);

            await _patientRepository.AddAsync(patient, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            patient = await _patientRepository.GetWithDetailsAsync(patient.Id, cancellationToken) ?? patient;
            return _mapper.Map<PatientResponse>(patient);
        }
        catch
        {
            // Compensation logic: Rollback Identity user on failure
            await _identityService.DeleteIdentityUserAsync(identityUserId, cancellationToken);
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

        return _mapper.Map<PatientResponse>(patient);
    }

    public async Task<PatientResponse?> GetPatientByNationalCodeAsync(string nationalCode, CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetByNationalCodeAsync(nationalCode, cancellationToken);
        if (patient is null)
        {
            return null;
        }

        return _mapper.Map<PatientResponse>(patient);
    }

    public async Task<IReadOnlyList<PatientResponse>> GetAllPatientsAsync(CancellationToken cancellationToken = default)
    {
        var patients = await _patientRepository.GetAllWithDetailsAsync(cancellationToken);
        return _mapper.Map<IReadOnlyList<PatientResponse>>(patients);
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

        return _mapper.Map<PatientResponse>(patient);
    }

    public async Task<bool> DeletePatientAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var patient = await _patientRepository.GetWithDetailsAsync(id, cancellationToken);
        if (patient is null)
        {
            return false;
        }

        patient.SoftDelete();
        if (patient.User is not null)
        {
            patient.User.SetActiveStatus(false);
        }

        _patientRepository.Update(patient);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<IReadOnlyList<PatientReportDto>> GetAdoPatientReportAsync(CancellationToken cancellationToken = default)
    {
        return await _patientReportService.GetHighPerformancePatientReportAsync(cancellationToken);
    }
}
