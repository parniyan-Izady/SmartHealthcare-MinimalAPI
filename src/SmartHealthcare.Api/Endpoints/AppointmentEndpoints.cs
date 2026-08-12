using FluentValidation;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Services;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Api.Endpoints;

public static class AppointmentEndpoints
{
    public static void MapAppointmentEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/appointments").WithTags("Appointments").RequireAuthorization();

        // 1. GetAll (with pagination, filtering, sorting)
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
        }).WithName("GetAllAppointments");

        // 2. GetById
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
        }).WithName("GetAppointmentById");

        // 3. Book Appointment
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
        }).WithName("BookAppointment");

        // 4. Cancel Appointment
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
        }).WithName("CancelAppointment");

        // 5. Complete Appointment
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
        }).WithName("CompleteAppointment");
    }
}
