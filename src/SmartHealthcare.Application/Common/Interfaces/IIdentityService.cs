using SmartHealthcare.Application.DTOs.Identity;

namespace SmartHealthcare.Application.Common.Interfaces;

public interface IIdentityService
{
    Task<(bool Succeeded, Guid UserId, IEnumerable<string> Errors)> CreateUserAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        string role,
        string? phoneNumber = null,
        CancellationToken cancellationToken = default);

    Task<(bool Succeeded, UserDetailsDto? User, IEnumerable<string> Errors)> ValidateUserCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    Task<UserDetailsDto?> GetUserDetailsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, UserDetailsDto>> GetUsersDetailsAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default);

    Task<bool> UpdateUserAsync(Guid userId, string firstName, string lastName, CancellationToken cancellationToken = default);

    Task<bool> UpdatePhoneNumberAsync(Guid userId, string phoneNumber, CancellationToken cancellationToken = default);

    Task<bool> SetUserActiveStatusAsync(Guid userId, bool isActive, CancellationToken cancellationToken = default);

    Task<bool> DeleteUserAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);
}

