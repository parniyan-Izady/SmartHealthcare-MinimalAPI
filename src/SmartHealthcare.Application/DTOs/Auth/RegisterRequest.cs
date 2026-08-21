using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Application.DTOs.Auth;

public record RegisterRequest(
    string FirstName,
    string LastName,
    string Email,
    string Password,
    UserRole Role
);
