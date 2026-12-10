using SmartHealthcare.Api.Extensions;

namespace SmartHealthcare.Api.Endpoints;

public static class EndpointExtensions
{
    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapApiHealthChecks();

        var v1 = app.MapGroup("/api/v1")
            .RequireRateLimiting(RateLimitPolicies.Api);

        v1.MapAuthEndpoints();
        v1.MapAppointmentsEndpoints();
        v1.MapDoctorsEndpoints();
        v1.MapPatientsEndpoints();
        v1.MapStaffEndpoints();

        return app;
    }
}
