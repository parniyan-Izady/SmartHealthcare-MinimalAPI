using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Infrastructure.Identity;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public Guid? UserId
    {
        get
        {
            var idClaim = User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                          ?? User?.FindFirst("sub")?.Value
                          ?? User?.FindFirst("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier")?.Value;

            return Guid.TryParse(idClaim, out var guid) ? guid : null;
        }
    }

    public string? Role => User?.FindFirst(ClaimTypes.Role)?.Value
                           ?? User?.FindFirst("role")?.Value
                           ?? User?.FindFirst("http://schemas.microsoft.com/ws/2008/06/identity/claims/role")?.Value;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public bool IsAdmin => string.Equals(Role, UserRole.Admin.ToString(), StringComparison.OrdinalIgnoreCase);

    public bool IsDoctor => string.Equals(Role, UserRole.Doctor.ToString(), StringComparison.OrdinalIgnoreCase);

    public bool IsPatient => string.Equals(Role, UserRole.Patient.ToString(), StringComparison.OrdinalIgnoreCase);
}
