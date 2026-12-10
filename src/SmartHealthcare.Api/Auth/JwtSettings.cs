namespace SmartHealthcare.Api.Auth;

public sealed class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string Issuer { get; init; } = "SmartHealthcare.Api";
    public string Audience { get; init; } = "SmartHealthcare.Clients";
    public string SecretKey { get; init; } = string.Empty;
    public int AccessTokenExpirationMinutes { get; init; } = 60;
    public int RefreshTokenExpirationDays { get; init; } = 7;
}
