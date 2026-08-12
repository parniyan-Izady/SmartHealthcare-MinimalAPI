using Microsoft.AspNetCore.Identity;
using SmartHealthcare.Application.Common.Interfaces;

namespace SmartHealthcare.Infrastructure.Identity;

public class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public IdentityService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<(bool Succeeded, Guid IdentityUserId, IEnumerable<string> Errors)> CreateIdentityUserAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email
        };

        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            return (false, Guid.Empty, result.Errors.Select(e => e.Description));
        }

        return (true, user.Id, Enumerable.Empty<string>());
    }

    public async Task<(bool Succeeded, Guid IdentityUserId, IEnumerable<string> Errors)> ValidateUserCredentialsAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            return (false, Guid.Empty, new[] { "User not found." });
        }

        var isValid = await _userManager.CheckPasswordAsync(user, password);
        if (!isValid)
        {
            return (false, Guid.Empty, new[] { "Invalid password." });
        }

        return (true, user.Id, Enumerable.Empty<string>());
    }

    public async Task<bool> DeleteIdentityUserAsync(Guid identityUserId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(identityUserId.ToString());
        if (user == null) return true;

        var result = await _userManager.DeleteAsync(user);
        return result.Succeeded;
    }
}
