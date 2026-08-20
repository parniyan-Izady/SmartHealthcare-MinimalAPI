using SmartHealthcare.Domain.Constants;
using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Api.Extensions;

public static class AuthorizationExtensions
{
    public static IServiceCollection AddRolePolicies(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            // 1. Admin Only Policy
            options.AddPolicy(AuthorizationPolicies.RequireAdmin, policy =>
                policy.RequireRole(nameof(UserRole.Admin)));

            // 2. Doctor Only Policy
            options.AddPolicy(AuthorizationPolicies.RequireDoctor, policy =>
                policy.RequireRole(nameof(UserRole.Doctor)));

            // 3. Patient Only Policy
            options.AddPolicy(AuthorizationPolicies.RequirePatient, policy =>
                policy.RequireRole(nameof(UserRole.Patient)));

            // 4. Doctor or Admin Policy
            options.AddPolicy(AuthorizationPolicies.RequireDoctorOrAdmin, policy =>
                policy.RequireRole(nameof(UserRole.Doctor), nameof(UserRole.Admin)));

            // 5. Patient or Admin Policy
            options.AddPolicy(AuthorizationPolicies.RequirePatientOrAdmin, policy =>
                policy.RequireRole(nameof(UserRole.Patient), nameof(UserRole.Admin)));

            // 6. Clinical & Hospital Staff Policy (Doctor, Nurse, Receptionist, Admin)
            options.AddPolicy(AuthorizationPolicies.RequireStaff, policy =>
                policy.RequireRole(
                    nameof(UserRole.Doctor),
                    nameof(UserRole.Nurse),
                    nameof(UserRole.Receptionist),
                    nameof(UserRole.Admin)));

            // 7. General Authenticated User Policy
            options.AddPolicy(AuthorizationPolicies.RequireAuthenticated, policy =>
                policy.RequireAuthenticatedUser());
        });

        return services;
    }
}
