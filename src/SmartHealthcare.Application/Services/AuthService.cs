using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs.Auth;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Domain.Enums;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Application.Services;

public class AuthService : IAuthService
{
    private readonly IIdentityService _identityService;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IPatientRepository _patientRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AuthService(
        IIdentityService identityService,
        IJwtTokenGenerator jwtTokenGenerator,
        IPatientRepository patientRepository,
        IUnitOfWork unitOfWork)
    {
        _identityService = identityService;
        _jwtTokenGenerator = jwtTokenGenerator;
        _patientRepository = patientRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var emailExists = await _identityService.EmailExistsAsync(request.Email, cancellationToken);
        if (emailExists)
        {
            throw new DomainException($"Email '{request.Email}' is already registered.");
        }

        var existingPatient = await _patientRepository.GetByNationalCodeAsync(request.NationalCode, cancellationToken);
        if (existingPatient is not null)
        {
            throw new DomainException("A patient with this national code already exists.");
        }

        string role = UserRole.Patient.ToString();

        var (succeeded, userId, errors) = await _identityService.CreateUserAsync(
            request.Email,
            request.Password,
            request.FirstName,
            request.LastName,
            role,
            phoneNumber: request.PhoneNumber,
            cancellationToken: cancellationToken);

        if (!succeeded)
        {
            var errorList = string.Join(", ", errors);
            throw new DomainException($"User registration failed: {errorList}");
        }

        try
        {
            var patient = new Patient(
                userId,
                request.NationalCode,
                request.DateOfBirth,
                request.Gender,
                request.MedicalInsuranceNumber,
                request.BloodGroup);

            await _patientRepository.AddAsync(patient, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await _identityService.DeleteUserAsync(userId, cancellationToken);
            throw;
        }

        var token = _jwtTokenGenerator.GenerateToken(userId, request.Email, request.FirstName, request.LastName, role);
        return new AuthResponse(userId, $"{request.FirstName} {request.LastName}".Trim(), request.Email, role, token);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var (succeeded, user, errors) = await _identityService.ValidateUserCredentialsAsync(request.Email, request.Password, cancellationToken);
        if (!succeeded || user == null)
        {
            throw new DomainException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            throw new DomainException("User account is inactive.");
        }

        var token = _jwtTokenGenerator.GenerateToken(user.UserId, user.Email, user.FirstName, user.LastName, user.Role);
        return new AuthResponse(user.UserId, user.FullName, user.Email, user.Role, token);
    }
}

