using MediatR;
using SmartHealthcare.Api.Auth;
using SmartHealthcare.Api.Contracts.Auth;
using SmartHealthcare.Api.Contracts.Common;
using SmartHealthcare.Api.Extensions;
using SmartHealthcare.Api.Filters;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.Features.Auth.Commands.RegisterUser;
using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Api.Endpoints;

public static class AuthEndpoints
{
    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/auth")
            .WithTags("Auth");

        group.MapPost("/login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .WithName("Login")
            .AddEndpointFilter<ValidationFilter<LoginRequest>>()
            .Produces<AuthTokenResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/register", RegisterAsync)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .WithName("RegisterPatient")
            .Produces<AuthTokenResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/refresh", RefreshAsync)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .WithName("RefreshToken")
            .AddEndpointFilter<ValidationFilter<RefreshTokenRequest>>()
            .Produces<AuthTokenResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/revoke", RevokeAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .WithName("RevokeRefreshToken")
            .AddEndpointFilter<ValidationFilter<RefreshTokenRequest>>()
            .Produces<ApiMessageResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/me", GetCurrentUserAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated)
            .WithName("GetCurrentUser")
            .Produces<CurrentUserResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        HttpContext httpContext,
        IJwtTokenService jwtTokenService,
        CancellationToken ct)
    {
        var ipAddress = GetClientIpAddress(httpContext);
        var result = await jwtTokenService.AuthenticateAsync(request.Email, request.Password, ipAddress, ct);
        if (!result.Succeeded || result.AccessToken is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized",
                detail: result.ErrorMessage ?? "Invalid email or password.");
        }

        return TypedResults.Ok(ToResponse(result));
    }

    private static async Task<IResult> RegisterAsync(
        RegisterPatientRequest request,
        HttpContext httpContext,
        ISender sender,
        IJwtTokenService jwtTokenService,
        CancellationToken ct)
    {
        var command = new RegisterUserCommand(
            request.FirstName,
            request.LastName,
            request.Email,
            request.Password,
            UserRole.Patient,
            request.PhoneNumber,
            request.NationalCode,
            request.DateOfBirth,
            request.Gender);

        var authResponse = await sender.Send(command, ct);
        var ipAddress = GetClientIpAddress(httpContext);
        var tokenResult = await jwtTokenService.IssueTokenForUserAsync(authResponse.UserId, ipAddress, ct);

        return TypedResults.Created("/api/v1/auth/me", ToResponse(tokenResult));
    }

    private static async Task<IResult> RefreshAsync(
        RefreshTokenRequest request,
        HttpContext httpContext,
        IJwtTokenService jwtTokenService,
        CancellationToken ct)
    {
        var ipAddress = GetClientIpAddress(httpContext);
        var result = await jwtTokenService.RefreshTokenAsync(request.RefreshToken, ipAddress, ct);
        if (!result.Succeeded || result.AccessToken is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized",
                detail: result.ErrorMessage ?? "Invalid refresh token.");
        }

        return TypedResults.Ok(ToResponse(result));
    }

    private static async Task<IResult> RevokeAsync(
        RefreshTokenRequest request,
        HttpContext httpContext,
        ICurrentUserService currentUserService,
        IJwtTokenService jwtTokenService,
        CancellationToken ct)
    {
        if (!currentUserService.UserId.HasValue)
        {
            return TypedResults.Unauthorized();
        }

        var ipAddress = GetClientIpAddress(httpContext);
        var revoked = await jwtTokenService.RevokeTokenAsync(
            request.RefreshToken,
            currentUserService.UserId.Value,
            ipAddress,
            ct);

        return revoked
            ? TypedResults.Ok(new ApiMessageResponse("Refresh token revoked successfully."))
            : TypedResults.NotFound();
    }

    private static async Task<IResult> GetCurrentUserAsync(
        ICurrentUserService currentUserService,
        IIdentityService identityService,
        CancellationToken ct)
    {
        if (!currentUserService.UserId.HasValue)
        {
            return TypedResults.Unauthorized();
        }

        var user = await identityService.GetUserByIdAsync(currentUserService.UserId.Value, ct);
        if (user is null)
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(new CurrentUserResponse(
            user.Id,
            user.Email ?? string.Empty,
            user.Role.ToString(),
            user.IsActive,
            currentUserService.PatientId,
            currentUserService.DoctorId));
    }

    private static AuthTokenResponse ToResponse(JwtAuthResult result) => new(
        result.AccessToken!,
        result.ExpiresAtUtc!.Value,
        result.RefreshToken!,
        result.RefreshTokenExpiresAtUtc!.Value,
        result.UserId,
        result.Email!,
        result.FullName!,
        result.Role!);

    private static string? GetClientIpAddress(HttpContext httpContext) =>
        httpContext.Connection.RemoteIpAddress?.ToString();
}
