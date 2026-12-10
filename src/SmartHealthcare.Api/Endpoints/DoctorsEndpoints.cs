using MediatR;
using Microsoft.AspNetCore.OutputCaching;
using SmartHealthcare.Api.Auth;
using SmartHealthcare.Api.Contracts.Common;
using SmartHealthcare.Api.Contracts.Doctors;
using SmartHealthcare.Api.Filters;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Features.Doctors.Commands.CreateDoctor;
using SmartHealthcare.Application.Features.Doctors.Commands.DeleteDoctor;
using SmartHealthcare.Application.Features.Doctors.Commands.UpdateDoctor;
using SmartHealthcare.Application.Features.Doctors.Queries.GetDoctorById;
using SmartHealthcare.Application.Features.Doctors.Queries.GetPagedDoctors;
using SmartHealthcare.Application.Features.DoctorSchedules.Commands.DeleteDoctorSchedule;
using SmartHealthcare.Application.Features.DoctorSchedules.Commands.DeleteDoctorTimeOff;
using SmartHealthcare.Application.Features.DoctorSchedules.Commands.SetDoctorSchedule;
using SmartHealthcare.Application.Features.DoctorSchedules.Commands.SetDoctorTimeOff;
using SmartHealthcare.Application.Features.DoctorSchedules.Queries.GetAvailableSlots;
using SmartHealthcare.Application.Features.DoctorSchedules.Queries.GetDoctorSchedules;
using SmartHealthcare.Application.Features.DoctorSchedules.Queries.GetDoctorTimeOffs;

namespace SmartHealthcare.Api.Endpoints;

public static class DoctorsEndpoints
{
    public static RouteGroupBuilder MapDoctorsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/doctors")
            .WithTags("Doctors");

        group.MapGet("/", GetPagedAsync)
            .AllowAnonymous()
            .CacheOutput("DoctorsCatalog")
            .WithName("GetDoctors")
            .Produces<PagedResult<DoctorResponse>>(StatusCodes.Status200OK);

        group.MapGet("/{id:guid}", GetByIdAsync)
            .AllowAnonymous()
            .CacheOutput("DoctorsCatalog")
            .WithName("GetDoctorById")
            .Produces<DoctorResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireAdmin)
            .WithName("CreateDoctor")
            .AddEndpointFilter<ValidationFilter<CreateDoctorCommand>>()
            .Produces<DoctorResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPut("/{id:guid}", UpdateAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireAdmin)
            .WithName("UpdateDoctor")
            .Produces<DoctorResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", DeleteAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireAdmin)
            .WithName("DeleteDoctor")
            .Produces<ApiMessageResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id:guid}/available-slots", GetAvailableSlotsAsync)
            .AllowAnonymous()
            .CacheOutput("DoctorsCatalog")
            .WithName("GetDoctorAvailableSlots")
            .Produces<DoctorAvailabilityDto>(StatusCodes.Status200OK);

        var scheduleGroup = group.MapGroup("/{id:guid}")
            .RequireAuthorization(AuthorizationPolicies.RequireDoctorOrAdmin)
            .AddEndpointFilter<DoctorOwnershipFilter>();

        scheduleGroup.MapGet("/schedules", GetSchedulesAsync)
            .WithName("GetDoctorSchedules")
            .Produces<IReadOnlyList<DoctorScheduleDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        scheduleGroup.MapPost("/schedules", SetScheduleAsync)
            .WithName("SetDoctorSchedule")
            .Produces<DoctorScheduleDto>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        scheduleGroup.MapDelete("/schedules/{scheduleId:guid}", DeleteScheduleAsync)
            .WithName("DeleteDoctorSchedule")
            .Produces<ApiMessageResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        scheduleGroup.MapGet("/time-offs", GetTimeOffsAsync)
            .WithName("GetDoctorTimeOffs")
            .Produces<IReadOnlyList<DoctorTimeOffDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        scheduleGroup.MapPost("/time-offs", SetTimeOffAsync)
            .WithName("SetDoctorTimeOff")
            .Produces<CreatedIdResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        scheduleGroup.MapDelete("/time-offs/{timeOffId:guid}", DeleteTimeOffAsync)
            .WithName("DeleteDoctorTimeOff")
            .Produces<ApiMessageResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> GetPagedAsync(
        [AsParameters] DoctorFilterParams filter,
        ISender sender,
        CancellationToken ct)
    {
        var query = new GetPagedDoctorsQuery(
            filter.Specialty,
            filter.SearchTerm,
            filter.IsActive,
            filter.Page ?? 1,
            filter.PageSize ?? 10,
            filter.SortBy ?? "LastName",
            filter.SortOrder ?? "asc");

        return TypedResults.Ok(await sender.Send(query, ct));
    }

    private static async Task<IResult> GetByIdAsync(Guid id, ISender sender, CancellationToken ct)
    {
        var doctor = await sender.Send(new GetDoctorByIdQuery(id), ct);
        return doctor is null ? TypedResults.NotFound() : TypedResults.Ok(doctor);
    }

    private static async Task<IResult> CreateAsync(
        CreateDoctorCommand command,
        ISender sender,
        IOutputCacheStore cacheStore,
        CancellationToken ct)
    {
        var created = await sender.Send(command, ct);
        await cacheStore.EvictByTagAsync("doctors", ct);
        return TypedResults.CreatedAtRoute(created, "GetDoctorById", new { id = created.Id });
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateDoctorRequest request,
        ISender sender,
        IOutputCacheStore cacheStore,
        CancellationToken ct)
    {
        var command = new UpdateDoctorCommand(
            id,
            request.FirstName,
            request.LastName,
            request.MedicalSpecialty,
            request.ConsultationFee,
            request.OfficeAddress,
            request.PhoneNumber);

        var updated = await sender.Send(command, ct);
        if (updated is null)
        {
            return TypedResults.NotFound();
        }

        await cacheStore.EvictByTagAsync("doctors", ct);
        return TypedResults.Ok(updated);
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        ISender sender,
        IOutputCacheStore cacheStore,
        CancellationToken ct)
    {
        var deleted = await sender.Send(new DeleteDoctorCommand(id), ct);
        if (!deleted)
        {
            return TypedResults.NotFound();
        }

        await cacheStore.EvictByTagAsync("doctors", ct);
        return TypedResults.Ok(new ApiMessageResponse("Doctor deleted successfully."));
    }

    private static async Task<IResult> GetAvailableSlotsAsync(
        Guid id,
        DateOnly date,
        ISender sender,
        CancellationToken ct)
    {
        var availability = await sender.Send(new GetAvailableSlotsQuery(id, date), ct);
        return TypedResults.Ok(availability);
    }

    private static async Task<IResult> GetSchedulesAsync(
        Guid id,
        ISender sender,
        CancellationToken ct)
    {
        var schedules = await sender.Send(new GetDoctorSchedulesQuery(id), ct);
        return TypedResults.Ok(schedules);
    }

    private static async Task<IResult> SetScheduleAsync(
        Guid id,
        SetDoctorScheduleRequest request,
        ISender sender,
        IOutputCacheStore cacheStore,
        CancellationToken ct)
    {
        var command = new SetDoctorScheduleCommand(
            id,
            request.DayOfWeek,
            request.StartTime,
            request.EndTime,
            request.SlotDurationMinutes);

        var schedule = await sender.Send(command, ct);
        await cacheStore.EvictByTagAsync("doctors", ct);
        return TypedResults.Ok(schedule);
    }

    private static async Task<IResult> DeleteScheduleAsync(
        Guid id,
        Guid scheduleId,
        ISender sender,
        IOutputCacheStore cacheStore,
        CancellationToken ct)
    {
        var removed = await sender.Send(new DeleteDoctorScheduleCommand(id, scheduleId), ct);
        if (!removed)
        {
            return TypedResults.NotFound();
        }

        await cacheStore.EvictByTagAsync("doctors", ct);
        return TypedResults.Ok(new ApiMessageResponse("Doctor schedule deleted successfully."));
    }

    private static async Task<IResult> GetTimeOffsAsync(
        Guid id,
        ISender sender,
        CancellationToken ct)
    {
        var timeOffs = await sender.Send(new GetDoctorTimeOffsQuery(id), ct);
        return TypedResults.Ok(timeOffs);
    }

    private static async Task<IResult> SetTimeOffAsync(
        Guid id,
        SetDoctorTimeOffRequest request,
        ISender sender,
        IOutputCacheStore cacheStore,
        CancellationToken ct)
    {
        var timeOffId = await sender.Send(new SetDoctorTimeOffCommand(id, request.DateUtc, request.Reason), ct);
        await cacheStore.EvictByTagAsync("doctors", ct);
        return TypedResults.Created($"/api/v1/doctors/{id}/time-offs/{timeOffId}", new CreatedIdResponse(timeOffId));
    }

    private static async Task<IResult> DeleteTimeOffAsync(
        Guid id,
        Guid timeOffId,
        ISender sender,
        IOutputCacheStore cacheStore,
        CancellationToken ct)
    {
        var removed = await sender.Send(new DeleteDoctorTimeOffCommand(id, timeOffId), ct);
        if (!removed)
        {
            return TypedResults.NotFound();
        }

        await cacheStore.EvictByTagAsync("doctors", ct);
        return TypedResults.Ok(new ApiMessageResponse("Doctor time-off deleted successfully."));
    }
}
