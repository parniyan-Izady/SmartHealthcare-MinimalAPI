namespace SmartHealthcare.Api.Endpoints;

public static class EndpointExtensions
{
    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapAuthEndpoints();
        routes.MapPatientEndpoints();
        routes.MapDoctorEndpoints();
        routes.MapAppointmentEndpoints();

        return routes;
    }
}
