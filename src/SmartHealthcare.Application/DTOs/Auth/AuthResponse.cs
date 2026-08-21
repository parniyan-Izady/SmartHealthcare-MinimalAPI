namespace SmartHealthcare.Application.DTOs.Auth;

public record AuthResponse(
    Guid UserId,
    string FullName,
    string Email,
    string Role,
    string Token
);
