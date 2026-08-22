namespace SmartHealthcare.Application.DTOs.Identity;

public record UserDetailsDto(
    Guid UserId,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string Role,
    bool IsActive);
