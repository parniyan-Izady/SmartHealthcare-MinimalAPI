using FluentValidation;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Services;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Api.Endpoints;

public static class PatientEndpoints
{
    public static void MapPatientEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/patients").WithTags("Patients").RequireAuthorization();

        // 1. GetAll
        group.MapGet("/", async (IPatientService patientService, CancellationToken ct) =>
        {
            var patients = await patientService.GetAllPatientsAsync(ct);
            return Results.Ok(patients);
        }).WithName("GetAllPatients");

        // 2. GetById
        group.MapGet("/{id:guid}", async (Guid id, IPatientService patientService, CancellationToken ct) =>
        {
            var patient = await patientService.GetPatientByIdAsync(id, ct);
            if (patient is null)
            {
                return Results.NotFound(new { message = $"Patient with ID '{id}' was not found." });
            }

            return Results.Ok(patient);
        }).WithName("GetPatientById");

        // 3. GetByNationalCode
        group.MapGet("/national-code/{nationalCode}", async (string nationalCode, IPatientService patientService, CancellationToken ct) =>
        {
            var patient = await patientService.GetPatientByNationalCodeAsync(nationalCode, ct);
            if (patient is null)
            {
                return Results.NotFound(new { message = $"Patient with national code '{nationalCode}' was not found." });
            }

            return Results.Ok(patient);
        }).WithName("GetPatientByNationalCode");

        // 4. Create
        group.MapPost("/", async (
            CreatePatientRequest request,
            IValidator<CreatePatientRequest> validator,
            IPatientService patientService,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            try
            {
                var response = await patientService.CreatePatientAsync(request, ct);
                return Results.Created($"/api/v1/patients/{response.Id}", response);
            }
            catch (DomainException ex)
            {
                return Results.BadRequest(new { message = ex.Message });
            }
        }).WithName("CreatePatient");

        // 5. Update
        group.MapPut("/{id:guid}", async (
            Guid id,
            UpdatePatientRequest request,
            IValidator<UpdatePatientRequest> validator,
            IPatientService patientService,
            CancellationToken ct) =>
        {
            var validationResult = await validator.ValidateAsync(request, ct);
            if (!validationResult.IsValid)
            {
                return Results.ValidationProblem(validationResult.ToDictionary());
            }

            var response = await patientService.UpdatePatientAsync(id, request, ct);
            if (response is null)
            {
                return Results.NotFound(new { message = $"Patient with ID '{id}' was not found." });
            }

            return Results.Ok(response);
        }).WithName("UpdatePatient");

        // 6. Delete
        group.MapDelete("/{id:guid}", async (Guid id, IPatientService patientService, CancellationToken ct) =>
        {
            bool deleted = await patientService.DeletePatientAsync(id, ct);
            if (!deleted)
            {
                return Results.NotFound(new { message = $"Patient with ID '{id}' was not found." });
            }

            return Results.NoContent();
        }).WithName("DeletePatient");

        // 7. ADO.NET High-Performance Report
        group.MapGet("/reports/ado", async (IPatientReportService reportService, CancellationToken ct) =>
        {
            var report = await reportService.GetHighPerformancePatientReportAsync(ct);
            return Results.Ok(report);
        }).WithName("GetAdoPatientReport");
    }
}

