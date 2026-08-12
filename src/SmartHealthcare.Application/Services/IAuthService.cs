using SmartHealthcare.Application.DTOs;

namespace SmartHealthcare.Application.Services;

// Orchestrates the authentication flow across Identity, Domain, and JWT services.
public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}

