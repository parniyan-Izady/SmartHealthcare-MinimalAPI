using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Application.Services;

public class AuthService : IAuthService
{
    private readonly IIdentityService _identityService;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public AuthService(
        IIdentityService identityService,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _identityService = identityService;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var emailExists = await _userRepository.ExistsByEmailAsync(request.Email, cancellationToken);
        if (emailExists)
        {
            throw new DomainException($"Email '{request.Email}' is already registered.");
        }

        // Phase 1: Create Identity Security User
        var (succeeded, identityUserId, errors) = await _identityService.CreateIdentityUserAsync(request.Email, request.Password, cancellationToken);
        if (!succeeded)
        {
            var errorList = string.Join(", ", errors);
            throw new DomainException($"User registration failed: {errorList}");
        }

        // Phase 2: Create Domain User Entity
        var domainUser = new User(request.FirstName, request.LastName, request.Email, request.Role, identityUserId);

        try
        {
            await _userRepository.AddAsync(domainUser, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            // Compensation: Rollback Identity User on Domain save failure
            await _identityService.DeleteIdentityUserAsync(identityUserId, cancellationToken);
            throw new DomainException($"User registration failed during domain profile creation: {ex.Message}");
        }

        var token = _jwtTokenGenerator.GenerateToken(domainUser);
        return new AuthResponse(domainUser.Id, $"{domainUser.FirstName} {domainUser.LastName}", domainUser.Email, domainUser.Role.ToString(), token);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var (succeeded, identityUserId, errors) = await _identityService.ValidateUserCredentialsAsync(request.Email, request.Password, cancellationToken);
        if (!succeeded)
        {
            throw new DomainException("Invalid email or password.");
        }

        var domainUser = await _userRepository.GetByIdentityUserIdAsync(identityUserId.ToString(), cancellationToken)
            ?? await _userRepository.GetByEmailAsync(request.Email, cancellationToken);

        if (domainUser == null)
        {
            throw new DomainException("User account profile not found.");
        }

        var token = _jwtTokenGenerator.GenerateToken(domainUser);
        return new AuthResponse(domainUser.Id, $"{domainUser.FirstName} {domainUser.LastName}", domainUser.Email, domainUser.Role.ToString(), token);
    }
}
