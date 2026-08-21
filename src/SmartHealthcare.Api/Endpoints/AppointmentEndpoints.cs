using FluentValidation;
using SmartHealthcare.Application.DTOs.Appointment;
using SmartHealthcare.Application.DTOs.Common;
using SmartHealthcare.Application.Services;
using SmartHealthcare.Domain.Constants;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Api.Endpoints;

public static class AppointmentEndpoints
{
    public static void MapAppointmentEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/appointments").WithTags("Appointments");

        // 1. GetAll (with pagination, filtering, sorting - Authenticated)
        // Pagination: each page requires a new request from the frontend.
        // Only the records of the requested page are returned, not all records at once.
        group.MapGet("/", async (
            Guid? doctorId,
            Guid? patientId,
            string? status,
            DateTime? fromDateUtc,
            DateTime? toDateUtc,
            int page,
            int pageSize,
            string? sortBy,
            string? sortOrder,
            IAppointmentService appointmentService,
            CancellationToken ct) =>
        {
            var pagedResult = await appointmentService.GetPagedAppointmentsAsync(
                doctorId,
                patientId,
                status,
                fromDateUtc,
                toDateUtc,
                page,
                pageSize,
                sortBy,
                sortOrder,
                ct);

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
            IValidator<BookAppointmentRequest> validator,
            IAppointmentService appointmentService,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            try
            {
                var response = await appointmentService.BookAppointmentAsync(request, ct);
                return Results.Created($"/api/v1/appointments/{response.Id}", response);
            }
            catch (NotFoundException ex)
            {
                return Results.NotFound(new { message = ex.Message });
            }
            catch (DomainException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        })
        .WithName("BookAppointment")
        .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated);

        // 4. Cancel Appointment (Patient, Doctor, Admin)
        group.MapPost("/{id:guid}/cancel", async (
            Guid id,
            CancelAppointmentRequest request,
            IValidator<CancelAppointmentRequest> validator,
            IAppointmentService appointmentService,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            bool cancelled = await appointmentService.CancelAppointmentAsync(id, request.Reason, ct);
            if (!cancelled)
            {
                return Results.NotFound(new { message = $"Appointment with ID '{id}' was not found." });
            }

            return Results.Ok(new { message = "Appointment cancelled successfully.", appointmentId = id });
        })
        .WithName("CancelAppointment")
        .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated);

        // 5. Complete Appointment (Doctor or Admin only)
        group.MapPost("/{id:guid}/complete", async (
            Guid id,
            CompleteAppointmentRequest? request,
            IValidator<CompleteAppointmentRequest> validator,
            IAppointmentService appointmentService,
            CancellationToken ct) =>
        {
            if (request is not null)
            {
                var validationResult = await validator.ValidateAsync(request, ct);
                if (!validationResult.IsValid)
                {
                    return Results.ValidationProblem(validationResult.ToDictionary());
                }
            }

            bool completed = await appointmentService.CompleteAppointmentAsync(id, ct);
            if (!completed)
            {
                return Results.NotFound(new { message = $"Appointment with ID '{id}' was not found." });
            }

            return Results.Ok(new { message = "Appointment completed successfully.", appointmentId = id });
        })
        .WithName("CompleteAppointment")
        .RequireAuthorization(AuthorizationPolicies.RequireDoctorOrAdmin);
    }
}
