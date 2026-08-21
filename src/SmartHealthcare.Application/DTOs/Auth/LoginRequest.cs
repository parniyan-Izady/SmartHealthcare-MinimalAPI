namespace SmartHealthcare.Application.DTOs.Auth;

public record LoginRequest(
    string Email,
    string Password
);
