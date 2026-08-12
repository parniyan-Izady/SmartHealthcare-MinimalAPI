using Microsoft.EntityFrameworkCore;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Application.Services;

// Orchestrates the authentication flow across Identity, Domain, and JWT services.
public class AuthService : IAuthService
{
    private readonly IIdentityService _identityService;
    private readonly IApplicationDbContext _dbContext;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public AuthService(IIdentityService identityService, IApplicationDbContext dbContext, IJwtTokenGenerator jwtTokenGenerator)
    {
        _identityService = identityService;
        _dbContext = dbContext;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var existingUser = await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);
        if (existingUser != null)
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
            _dbContext.Users.Add(domainUser);
            await _dbContext.SaveChangesAsync(cancellationToken);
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

        var domainUser = await _dbContext.Users.FirstOrDefaultAsync(u => u.IdentityUserId == identityUserId, cancellationToken)
            ?? await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);

        if (domainUser == null)
        {
            throw new DomainException("User account profile not found.");
        }

        var token = _jwtTokenGenerator.GenerateToken(domainUser);
        return new AuthResponse(domainUser.Id, $"{domainUser.FirstName} {domainUser.LastName}", domainUser.Email, domainUser.Role.ToString(), token);
    }
}
