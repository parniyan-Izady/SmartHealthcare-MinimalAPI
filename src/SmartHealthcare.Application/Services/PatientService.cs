using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs.Patient;
using SmartHealthcare.Application.Mappings.Patient;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Domain.Enums;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Application.Services;

public class PatientService : IPatientService
{
    private readonly IPatientRepository _patientRepository;
    private readonly IIdentityService _identityService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IUnitOfWork _unitOfWork;

    public PatientService(
        IPatientRepository patientRepository,
        IIdentityService identityService,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork)
    {
        _patientRepository = patientRepository;
        _identityService = identityService;
        _currentUserService = currentUserService;
        _unitOfWork = unitOfWork;
    }

    public async Task<PatientResponse> CreatePatientAsync(
        CreatePatientRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.IsInRole(UserRole.Admin))
        {
            throw new ForbiddenException("You are not authorized to perform this action.");
        }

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

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var (succeeded, userId, errors) = await _identityService.CreateUserAsync(
                request.Email,
                request.Password,
                request.FirstName,
                request.LastName,
                UserRole.Patient.ToString(),
                request.PhoneNumber,
                cancellationToken);

            if (!succeeded)
            {
                var errorMsg = string.Join(", ", errors);
                throw new DomainException($"Failed to create user account: {errorMsg}");
            }

            var patient = request.ToEntity(userId);

            await _patientRepository.AddAsync(patient, cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            return patient.ToResponse($"{request.FirstName} {request.LastName}".Trim(), request.Email, request.PhoneNumber);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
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

        if (!_currentUserService.IsInRole(UserRole.Admin, UserRole.Doctor, UserRole.Nurse, UserRole.Receptionist, UserRole.Patient))
        {
            throw new ForbiddenException("You are not authorized to perform this action.");
        }

        if (_currentUserService.IsInRole(UserRole.Patient) && patient.UserId != _currentUserService.UserId)
        {
            throw new ForbiddenException("You are not authorized to perform this action.");
        }

        var user = await _identityService.GetUserDetailsAsync(patient.UserId, cancellationToken);

        return patient.ToResponse(user);
    }

    public async Task<PatientResponse?> GetPatientByNationalCodeAsync(string nationalCode, CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.IsInRole(UserRole.Admin, UserRole.Doctor, UserRole.Nurse, UserRole.Receptionist))
        {
            throw new ForbiddenException("You are not authorized to perform this action.");
        }

        var patient = await _patientRepository.GetByNationalCodeAsync(nationalCode, cancellationToken);
        if (patient is null)
        {
            return null;
        }

        var user = await _identityService.GetUserDetailsAsync(patient.UserId, cancellationToken);

        return patient.ToResponse(user);
    }

    public async Task<IReadOnlyList<PatientResponse>> GetAllPatientsAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.IsInRole(UserRole.Admin, UserRole.Doctor, UserRole.Nurse, UserRole.Receptionist))
        {
            throw new ForbiddenException("You are not authorized to perform this action.");
        }

        var patients = await _patientRepository.GetAllWithDetailsAsync(cancellationToken);
        if (patients.Count == 0) return Array.Empty<PatientResponse>();

        var userIds = patients.Select(p => p.UserId).Distinct();
        var usersMap = await _identityService.GetUsersDetailsAsync(userIds, cancellationToken);

        return patients.Select(patient =>
        {
            usersMap.TryGetValue(patient.UserId, out var user);
            return patient.ToResponse(user);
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

        if (!_currentUserService.IsInRole(UserRole.Admin, UserRole.Patient))
        {
            throw new ForbiddenException("You are not authorized to perform this action.");
        }

        if (_currentUserService.IsInRole(UserRole.Patient) && patient.UserId != _currentUserService.UserId)
        {
            throw new ForbiddenException("You are not authorized to perform this action.");
        }

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            patient.UpdateInsuranceAndBloodGroup(request.MedicalInsuranceNumber);

            if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
            {
                var phoneUpdated = await _identityService.UpdatePhoneNumberAsync(patient.UserId, request.PhoneNumber, cancellationToken);
                if (!phoneUpdated)
                {
                    throw new DomainException($"Failed to update phone number for patient {id}.");
                }
            }

            await _unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        var user = await _identityService.GetUserDetailsAsync(patient.UserId, cancellationToken);

        return patient.ToResponse(user);
    }

    public async Task<bool> DeletePatientAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.IsInRole(UserRole.Admin))
        {
            throw new ForbiddenException("You are not authorized to perform this action.");
        }

        var patient = await _patientRepository.GetWithDetailsAsync(id, cancellationToken);
        if (patient is null)
        {
            return false;
        }

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            patient.SoftDelete();

            var statusUpdated = await _identityService.SetUserActiveStatusAsync(patient.UserId, false, cancellationToken);
            if (!statusUpdated)
            {
                throw new DomainException($"Failed to deactivate user account for patient {id}.");
            }

            await _unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }

        return true;
    }

    public async Task<IReadOnlyList<PatientReportResponse>> GetPatientReportsAsync(CancellationToken cancellationToken = default)
    {
        if (!_currentUserService.IsInRole(UserRole.Admin, UserRole.Doctor))
        {
            throw new ForbiddenException("You are not authorized to perform this action.");
        }

        return await _patientRepository.GetPatientReportsAsync(cancellationToken);
    }
}
