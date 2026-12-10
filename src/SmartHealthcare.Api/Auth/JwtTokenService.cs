using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Enums;
using SmartHealthcare.Infrastructure.Identity;
using SmartHealthcare.Infrastructure.Persistence.DbContext;

namespace SmartHealthcare.Api.Auth;

public interface IJwtTokenService
{
    Task<JwtAuthResult> AuthenticateAsync(
        string email,
        string password,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);

    Task<JwtAuthResult> IssueTokenForUserAsync(
        Guid userId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);

    Task<JwtAuthResult> RefreshTokenAsync(
        string refreshToken,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);

    Task<bool> RevokeTokenAsync(
        string refreshToken,
        Guid userId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
}

public sealed record JwtAuthResult(
    bool Succeeded,
    string? AccessToken,
    DateTime? ExpiresAtUtc,
    string? RefreshToken,
    DateTime? RefreshTokenExpiresAtUtc,
    Guid UserId,
    string? Email,
    string? FullName,
    string? Role,
    string? ErrorMessage
);

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _dbContext;
    private readonly IPatientRepository _patientRepository;
    private readonly IDoctorRepository _doctorRepository;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<JwtTokenService> _logger;

    public JwtTokenService(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext dbContext,
        IPatientRepository patientRepository,
        IDoctorRepository doctorRepository,
        IOptions<JwtSettings> jwtOptions,
        ILogger<JwtTokenService> logger)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _patientRepository = patientRepository;
        _doctorRepository = doctorRepository;
        _jwtSettings = jwtOptions.Value;
        _logger = logger;
    }

    public async Task<JwtAuthResult> AuthenticateAsync(
        string email,
        string password,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return Failed("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            return Failed("Your account has been deactivated. Please contact support.");
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return Failed("Account is locked out. Please try again later.");
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, password);
        if (!passwordValid)
        {
            await _userManager.AccessFailedAsync(user);
            return Failed("Invalid email or password.");
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        return await IssueTokenPairAsync(user, ipAddress, cancellationToken);
    }

    public async Task<JwtAuthResult> IssueTokenForUserAsync(
        Guid userId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null || !user.IsActive)
        {
            return Failed("User account is unavailable.");
        }

        return await IssueTokenPairAsync(user, ipAddress, cancellationToken);
    }

    public async Task<JwtAuthResult> RefreshTokenAsync(
        string refreshToken,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = HashToken(refreshToken);

        var existingToken = await _dbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (existingToken is null)
        {
            return Failed("Invalid refresh token.");
        }

        // Reuse detection: if a revoked token is presented again, revoke all active tokens for that user.
        if (existingToken.IsRevoked)
        {
            _logger.LogWarning(
                "[SECURITY] Attempted reuse of revoked refresh token for User {UserId} from IP {IpAddress}. Revoking all active tokens.",
                existingToken.UserId, ipAddress);

            var activeTokens = await _dbContext.RefreshTokens
                .Where(rt => rt.UserId == existingToken.UserId && rt.RevokedAtUtc == null && rt.ExpiresAtUtc > DateTime.UtcNow)
                .ToListAsync(cancellationToken);

            foreach (var activeToken in activeTokens)
            {
                activeToken.Revoke(ipAddress, "Attempted reuse of revoked ancestor token.");
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return Failed("Refresh token has been revoked.");
        }

        if (existingToken.IsExpired)
        {
            return Failed("Refresh token has expired.");
        }

        var user = existingToken.User;
        if (!user.IsActive || await _userManager.IsLockedOutAsync(user))
        {
            return Failed("User account is unavailable.");
        }

        var (newRawRefreshToken, newRefreshEntity) = CreateRefreshTokenEntity(user.Id, ipAddress);
        existingToken.Revoke(ipAddress, "Replaced by new refresh token", newRefreshEntity.TokenHash);

        _dbContext.RefreshTokens.Add(newRefreshEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await BuildAccessTokenResultAsync(
            user,
            newRawRefreshToken,
            newRefreshEntity.ExpiresAtUtc,
            cancellationToken);
    }

    public async Task<bool> RevokeTokenAsync(
        string refreshToken,
        Guid userId,
        string? ipAddress = null,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = HashToken(refreshToken);

        var existingToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash && rt.UserId == userId, cancellationToken);

        if (existingToken is null || !existingToken.IsActive)
        {
            return false;
        }

        existingToken.Revoke(ipAddress, "Revoked by user");
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<JwtAuthResult> IssueTokenPairAsync(
        ApplicationUser user,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var (rawRefreshToken, refreshEntity) = CreateRefreshTokenEntity(user.Id, ipAddress);

        _dbContext.RefreshTokens.Add(refreshEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await BuildAccessTokenResultAsync(
            user,
            rawRefreshToken,
            refreshEntity.ExpiresAtUtc,
            cancellationToken);
    }

    private (string RawToken, RefreshToken Entity) CreateRefreshTokenEntity(Guid userId, string? ipAddress)
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);
        var rawToken = Convert.ToBase64String(randomBytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

        var tokenHash = HashToken(rawToken);
        var now = DateTime.UtcNow;

        var entity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = tokenHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(_jwtSettings.RefreshTokenExpirationDays),
            CreatedByIp = ipAddress
        };

        return (rawToken, entity);
    }

    private static string HashToken(string rawToken)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hashBytes);
    }

    private async Task<JwtAuthResult> BuildAccessTokenResultAsync(
        ApplicationUser user,
        string refreshToken,
        DateTime refreshTokenExpiresAtUtc,
        CancellationToken cancellationToken)
    {
        var roleName = user.Role.ToString();
        var fullName = user.Email ?? roleName;

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, roleName),
            new("role", roleName)
        };

        if (user.Role == UserRole.Patient)
        {
            var patient = await _patientRepository.GetByUserIdAsync(user.Id, cancellationToken);
            if (patient is not null)
            {
                fullName = $"{patient.FirstName} {patient.LastName}".Trim();
                claims.Add(new Claim("PatientId", patient.Id.ToString()));
                claims.Add(new Claim(ClaimTypes.Name, fullName));
            }
        }
        else if (user.Role == UserRole.Doctor)
        {
            var doctor = await _doctorRepository.GetByUserIdAsync(user.Id, cancellationToken);
            if (doctor is not null)
            {
                fullName = $"{doctor.FirstName} {doctor.LastName}".Trim();
                claims.Add(new Claim("DoctorId", doctor.Id.ToString()));
                claims.Add(new Claim(ClaimTypes.Name, fullName));
            }
        }
        else
        {
            claims.Add(new Claim(ClaimTypes.Name, fullName));
        }

        var keyBytes = Encoding.UTF8.GetBytes(_jwtSettings.SecretKey);
        var signingCredentials = new SigningCredentials(
            new SymmetricSecurityKey(keyBytes),
            SecurityAlgorithms.HmacSha256);

        var expiresAtUtc = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAtUtc,
            signingCredentials: signingCredentials);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        return new JwtAuthResult(
            Succeeded: true,
            AccessToken: tokenString,
            ExpiresAtUtc: expiresAtUtc,
            RefreshToken: refreshToken,
            RefreshTokenExpiresAtUtc: refreshTokenExpiresAtUtc,
            UserId: user.Id,
            Email: user.Email,
            FullName: fullName,
            Role: roleName,
            ErrorMessage: null);
    }

    private static JwtAuthResult Failed(string errorMessage) =>
        new(false, null, null, null, null, Guid.Empty, null, null, null, errorMessage);
}
