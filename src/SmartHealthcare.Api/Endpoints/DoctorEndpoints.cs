using FluentValidation;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Services;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Api.Endpoints;

public static class DoctorEndpoints
{
    public static void MapDoctorEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/doctors").WithTags("Doctors");

        // 1. GetAll (with pagination, filtering, sorting)
        group.MapGet("/", async (
            string? specialty,
            string? searchTerm,
            bool? isActive,
            int page,
            int pageSize,
            string? sortBy,
            string? sortOrder,
            IDoctorService doctorService,
            CancellationToken ct) =>
        {
            var pagedResult = await doctorService.GetPagedDoctorsAsync(
                specialty,
                searchTerm,
                isActive,
                page,
                pageSize,
                sortBy,
                sortOrder,
                ct);

            return Results.Ok(pagedResult);
        }).WithName("GetAllDoctors");

        // 2. SearchBySpecialty
        group.MapGet("/search", async (
            string specialty,
            IDoctorService doctorService,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(specialty))
            {
                return Results.BadRequest(new { message = "Specialty search parameter is required." });
            }

            var doctors = await doctorService.SearchBySpecialtyAsync(specialty, ct);
            return Results.Ok(doctors);
        }).WithName("SearchDoctorsBySpecialty");

        // 3. GetById
        group.MapGet("/{id:guid}", async (
            Guid id,
            IDoctorService doctorService,
            CancellationToken ct) =>
        {
            var doctor = await doctorService.GetDoctorByIdAsync(id, ct);
            if (doctor is null)
            {
                return Results.NotFound(new { message = $"Doctor with ID '{id}' was not found." });
            }

            return Results.Ok(doctor);
        }).WithName("GetDoctorById");

        // 4. Create
        group.MapPost("/", async (
            CreateDoctorRequest request,
            IValidator<CreateDoctorRequest> validator,
            IDoctorService doctorService,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            try
            {
                var response = await doctorService.CreateDoctorAsync(request, ct);
                return Results.Created($"/api/v1/doctors/{response.Id}", response);
            }
            catch (DomainException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        }).WithName("CreateDoctor").RequireAuthorization();

        // 5. Update
        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateDoctorRequest request,
            IValidator<UpdateDoctorRequest> validator,
            IDoctorService doctorService,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            var response = await doctorService.UpdateDoctorAsync(id, request, ct);
            if (response is null)
            {
                return Results.NotFound(new { message = $"Doctor with ID '{id}' was not found." });
            }

            return Results.Ok(response);
        }).WithName("UpdateDoctor").RequireAuthorization();

        // 6. Delete (Soft delete)
        group.MapDelete("/{id:guid}", async (
            Guid id,
            IDoctorService doctorService,
            CancellationToken ct) =>
        {
            bool deleted = await doctorService.DeleteDoctorAsync(id, ct);
            if (!deleted)
            {
                return Results.NotFound(new { message = $"Doctor with ID '{id}' was not found." });
            }

            return Results.NoContent();
        }).WithName("DeleteDoctor").RequireAuthorization();
    }
}
