using SmartHealthcare.Api.Auth;
using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Api.Extensions;

public static class AuthorizationExtensions
{
    public static IServiceCollection AddRolePolicies(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.RequireAdmin, policy =>
                policy.RequireRole(nameof(UserRole.SuperAdmin), nameof(UserRole.Admin)));

            options.AddPolicy(AuthorizationPolicies.RequireDoctor, policy =>
                policy.RequireRole(nameof(UserRole.Doctor)));

            options.AddPolicy(AuthorizationPolicies.RequirePatient, policy =>
                policy.RequireRole(nameof(UserRole.Patient)));

            options.AddPolicy(AuthorizationPolicies.RequireDoctorOrAdmin, policy =>
                policy.RequireRole(
                    nameof(UserRole.SuperAdmin),
                    nameof(UserRole.Admin),
                    nameof(UserRole.Doctor)));

            options.AddPolicy(AuthorizationPolicies.RequirePatientOrAdmin, policy =>
                policy.RequireRole(
                    nameof(UserRole.SuperAdmin),
                    nameof(UserRole.Admin),
                    nameof(UserRole.Patient)));

            options.AddPolicy(AuthorizationPolicies.RequireReceptionOrAdmin, policy =>
                policy.RequireRole(
                    nameof(UserRole.SuperAdmin),
                    nameof(UserRole.Admin),
                    nameof(UserRole.Receptionist)));

            options.AddPolicy(AuthorizationPolicies.RequireBookingRoles, policy =>
                policy.RequireRole(
                    nameof(UserRole.SuperAdmin),
                    nameof(UserRole.Admin),
                    nameof(UserRole.Patient),
                    nameof(UserRole.Receptionist)));

            options.AddPolicy(AuthorizationPolicies.RequireStaff, policy =>
                policy.RequireRole(
                    nameof(UserRole.SuperAdmin),
                    nameof(UserRole.Admin),
                    nameof(UserRole.Doctor),
                    nameof(UserRole.Receptionist)));

            options.AddPolicy(AuthorizationPolicies.RequireAuthenticated, policy =>
                policy.RequireAuthenticatedUser());
        });

        return services;
    }
}
