using SmartHealthcare.Api.Filters;
using SmartHealthcare.Application.DTOs.Doctor;
using SmartHealthcare.Application.Services;
using SmartHealthcare.Domain.Constants;

namespace SmartHealthcare.Api.Endpoints;

public static class DoctorEndpoints
{
    public static void MapDoctorEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/doctors").WithTags("Doctors");

        // 1. GetAll (Publicly browsable or authenticated)
        group.MapGet("/", async (
            [AsParameters] DoctorQuery query,
            IDoctorService doctorService,
            CancellationToken ct) =>
        {
            var pagedResult = await doctorService.GetPagedDoctorsAsync(query, ct);
            return Results.Ok(pagedResult);
        }).WithName("GetAllDoctors");

        // 2. SearchBySpecialty (Publicly browsable)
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

        // 3. GetById (Publicly browsable)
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

        // 4. Create Doctor (Admin only)
        group.MapPost("/", async (
            CreateDoctorRequest request,
            IDoctorService doctorService,
            CancellationToken ct) =>
        {
            var response = await doctorService.CreateDoctorAsync(request, ct);
            return Results.Created($"/api/v1/doctors/{response.Id}", response);
        })
        .WithName("CreateDoctor")
        .RequireAuthorization(AuthorizationPolicies.RequireAdmin)
        .AddEndpointFilter<ValidationFilter<CreateDoctorRequest>>();

        // 5. Update Doctor Profile (Doctor or Admin)
        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdateDoctorRequest request,
            IDoctorService doctorService,
            CancellationToken ct) =>
        {
            var response = await doctorService.UpdateDoctorAsync(id, request, ct);
            if (response is null)
            {
                return Results.NotFound(new { message = $"Doctor with ID '{id}' was not found." });
            }

            return Results.Ok(response);
        })
        .WithName("UpdateDoctor")
        .RequireAuthorization(AuthorizationPolicies.RequireDoctorOrAdmin)
        .AddEndpointFilter<ValidationFilter<UpdateDoctorRequest>>();

        // 6. Delete Doctor (Admin only)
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
        })
        .WithName("DeleteDoctor")
        .RequireAuthorization(AuthorizationPolicies.RequireAdmin);
    }
}
