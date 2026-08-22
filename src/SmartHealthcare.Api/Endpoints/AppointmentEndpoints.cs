using SmartHealthcare.Api.Filters;
using SmartHealthcare.Application.DTOs.Appointment;
using SmartHealthcare.Application.Services;
using SmartHealthcare.Domain.Constants;

namespace SmartHealthcare.Api.Endpoints;

public static class AppointmentEndpoints
{
    public static void MapAppointmentEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/appointments").WithTags("Appointments");

        // 1. GetAll (with pagination, filtering, sorting - Authenticated)
        group.MapGet("/", async (
            [AsParameters] AppointmentQuery query,
            IAppointmentService appointmentService,
            CancellationToken ct) =>
        {
            var pagedResult = await appointmentService.GetPagedAppointmentsAsync(query, ct);
            return Results.Ok(pagedResult);
        })
        .WithName("GetAllAppointments")
        .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated);

        // 2. GetById (Authenticated)
        group.MapGet("/{id:guid}", async (
            Guid id,
            IAppointmentService appointmentService,
            CancellationToken ct) =>
        {
            var appointment = await appointmentService.GetAppointmentByIdAsync(id, ct);
            if (appointment is null)
            {
                return Results.NotFound(new { message = $"Appointment with ID '{id}' was not found." });
            }

            return Results.Ok(appointment);
        })
        .WithName("GetAppointmentById")
        .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated);

        // 3. Book Appointment (Patient, Receptionist, Admin)
        group.MapPost("/book", async (
            BookAppointmentRequest request,
            IAppointmentService appointmentService,
            CancellationToken ct) =>
        {
            var response = await appointmentService.BookAppointmentAsync(request, ct);
            return Results.Created($"/api/v1/appointments/{response.Id}", response);
        })
        .WithName("BookAppointment")
        .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated)
        .AddEndpointFilter<ValidationFilter<BookAppointmentRequest>>();

        // 4. Cancel Appointment (Patient, Doctor, Admin)
        group.MapPost("/{id:guid}/cancel", async (
            Guid id,
            CancelAppointmentRequest request,
            IAppointmentService appointmentService,
            CancellationToken ct) =>
        {
            bool cancelled = await appointmentService.CancelAppointmentAsync(id, request.Reason, ct);
            if (!cancelled)
            {
                return Results.NotFound(new { message = $"Appointment with ID '{id}' was not found." });
            }

            return Results.Ok(new { message = "Appointment cancelled successfully.", appointmentId = id });
        })
        .WithName("CancelAppointment")
        .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated)
        .AddEndpointFilter<ValidationFilter<CancelAppointmentRequest>>();

        // 5. Complete Appointment (Doctor or Admin only)
        group.MapPost("/{id:guid}/complete", async (
            Guid id,
            CompleteAppointmentRequest? request,
            IAppointmentService appointmentService,
            CancellationToken ct) =>
        {
            bool completed = await appointmentService.CompleteAppointmentAsync(id, ct);
            if (!completed)
            {
                return Results.NotFound(new { message = $"Appointment with ID '{id}' was not found." });
            }

            return Results.Ok(new { message = "Appointment completed successfully.", appointmentId = id });
        })
        .WithName("CompleteAppointment")
        .RequireAuthorization(AuthorizationPolicies.RequireDoctorOrAdmin)
        .AddEndpointFilter<ValidationFilter<CompleteAppointmentRequest>>();
    }
}
