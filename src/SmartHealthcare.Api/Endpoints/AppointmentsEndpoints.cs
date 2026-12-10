using MediatR;
using SmartHealthcare.Api.Auth;
using SmartHealthcare.Api.Contracts.Appointments;
using SmartHealthcare.Api.Filters;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Features.Appointments.Commands.BookAppointment;
using SmartHealthcare.Application.Features.Appointments.Commands.CancelAppointment;
using SmartHealthcare.Application.Features.Appointments.Commands.CompleteAppointment;
using SmartHealthcare.Application.Features.Appointments.Commands.MarkNoShow;
using SmartHealthcare.Application.Features.Appointments.Commands.RescheduleAppointment;
using SmartHealthcare.Application.Features.Appointments.Queries.GetAppointmentById;
using SmartHealthcare.Application.Features.Appointments.Queries.GetPagedAppointments;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Api.Endpoints;

public static class AppointmentsEndpoints
{
    public static RouteGroupBuilder MapAppointmentsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/appointments")
            .WithTags("Appointments")
            .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated);

        group.MapGet("/", GetPagedAsync)
            .WithName("GetAppointments")
            .Produces<PagedResult<AppointmentResponse>>(StatusCodes.Status200OK);

        group.MapGet("/{id:guid}", GetByIdAsync)
            .WithName("GetAppointmentById")
            .Produces<AppointmentResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", BookAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireReceptionOrAdmin)
            .WithName("BookAppointment")
            .AddEndpointFilter<ValidationFilter<BookAppointmentRequest>>()
            .Produces<AppointmentResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/me", BookForCurrentPatientAsync)
            .RequireAuthorization(AuthorizationPolicies.RequirePatient)
            .WithName("BookMyAppointment")
            .Produces<AppointmentResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/{id:guid}/cancel", CancelAsync)
            .WithName("CancelAppointment")
            .Produces<AppointmentActionResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id:guid}/reschedule", RescheduleAsync)
            .WithName("RescheduleAppointment")
            .Produces<AppointmentResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/complete", CompleteAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireStaff)
            .WithName("CompleteAppointment")
            .Produces<AppointmentActionResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/no-show", MarkNoShowAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireStaff)
            .WithName("MarkAppointmentNoShow")
            .Produces<AppointmentActionResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> GetPagedAsync(
        [AsParameters] AppointmentFilterParams filter,
        ICurrentUserService currentUserService,
        ISender sender,
        CancellationToken ct)
    {
        var doctorId = filter.DoctorId;
        var patientId = filter.PatientId;

        var isStaff = currentUserService.IsInRole(UserRole.SuperAdmin, UserRole.Admin, UserRole.Receptionist);
        if (!isStaff)
        {
            if (currentUserService.IsInRole(UserRole.Doctor))
            {
                doctorId = currentUserService.DoctorId;
            }
            else if (currentUserService.IsInRole(UserRole.Patient))
            {
                patientId = currentUserService.PatientId;
            }
        }

        var query = new GetPagedAppointmentsQuery(
            doctorId,
            patientId,
            filter.Status,
            filter.FromDateUtc,
            filter.ToDateUtc,
            filter.Page ?? 1,
            filter.PageSize ?? 10,
            filter.SortBy ?? "StartUtc",
            filter.SortOrder ?? "asc");

        var result = await sender.Send(query, ct);
        return TypedResults.Ok(result);
    }

    private static async Task<IResult> GetByIdAsync(
        Guid id,
        ISender sender,
        CancellationToken ct)
    {
        var appointment = await sender.Send(new GetAppointmentByIdQuery(id), ct);
        return appointment is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(appointment);
    }

    private static async Task<IResult> BookAsync(
        BookAppointmentRequest request,
        IPatientRepository patientRepository,
        ISender sender,
        CancellationToken ct)
    {
        var patient = await patientRepository.GetByNationalCodeAsync(request.PatientNationalCode, ct);
        if (patient is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Patient Not Found",
                detail: $"Patient with national code '{request.PatientNationalCode}' was not found.");
        }

        var command = new BookAppointmentCommand(
            patient.Id,
            request.DoctorId,
            request.StartTimeUtc,
            request.ReasonForVisit);

        var created = await sender.Send(command, ct);
        return TypedResults.CreatedAtRoute(created, "GetAppointmentById", new { id = created.Id });
    }

    private static async Task<IResult> BookForCurrentPatientAsync(
        BookMyAppointmentRequest request,
        ICurrentUserService currentUserService,
        ISender sender,
        CancellationToken ct)
    {
        if (!currentUserService.PatientId.HasValue)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Patient Profile Missing",
                detail: "Patient profile not found for the current account.");
        }

        var command = new BookAppointmentCommand(
            currentUserService.PatientId.Value,
            request.DoctorId,
            request.StartTimeUtc,
            request.ReasonForVisit);

        var created = await sender.Send(command, ct);
        return TypedResults.CreatedAtRoute(created, "GetAppointmentById", new { id = created.Id });
    }

    private static async Task<IResult> CancelAsync(
        Guid id,
        CancelAppointmentRequest request,
        ISender sender,
        CancellationToken ct)
    {
        var succeeded = await sender.Send(new CancelAppointmentCommand(id, request.Reason), ct);
        return succeeded
            ? TypedResults.Ok(new AppointmentActionResponse(id, "Appointment cancelled successfully."))
            : TypedResults.NotFound();
    }

    private static async Task<IResult> RescheduleAsync(
        Guid id,
        RescheduleAppointmentRequest request,
        ISender sender,
        CancellationToken ct)
    {
        var updated = await sender.Send(new RescheduleAppointmentCommand(id, request.NewStartTimeUtc), ct);
        return updated is null ? TypedResults.NotFound() : TypedResults.Ok(updated);
    }

    private static async Task<IResult> CompleteAsync(
        Guid id,
        ISender sender,
        CancellationToken ct)
    {
        var succeeded = await sender.Send(new CompleteAppointmentCommand(id), ct);
        return succeeded
            ? TypedResults.Ok(new AppointmentActionResponse(id, "Appointment completed successfully."))
            : TypedResults.NotFound();
    }

    private static async Task<IResult> MarkNoShowAsync(
        Guid id,
        ISender sender,
        CancellationToken ct)
    {
        var succeeded = await sender.Send(new MarkNoShowCommand(id), ct);
        return succeeded
            ? TypedResults.Ok(new AppointmentActionResponse(id, "Appointment marked as no-show."))
            : TypedResults.NotFound();
    }
}
