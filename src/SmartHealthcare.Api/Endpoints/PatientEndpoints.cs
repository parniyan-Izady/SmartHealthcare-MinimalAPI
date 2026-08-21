using FluentValidation;
using SmartHealthcare.Application.DTOs.Patient;
using SmartHealthcare.Application.Services;
using SmartHealthcare.Domain.Constants;
using SmartHealthcare.Domain.Exceptions;

namespace SmartHealthcare.Api.Endpoints;

public static class PatientEndpoints
{
    public static void MapPatientEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/v1/patients").WithTags("Patients");

        // 1. GetAll (Doctors, Nurses, Receptionists, Admins)
        group.MapGet("/", async (IPatientService patientService, CancellationToken ct) =>
        {
            var patients = await patientService.GetAllPatientsAsync(ct);
            return Results.Ok(patients);
        })
        .WithName("GetAllPatients")
        .RequireAuthorization(AuthorizationPolicies.RequireStaff);

        // 2. GetById (Patients, Doctors, Admins)
        group.MapGet("/{id:guid}", async (Guid id, IPatientService patientService, CancellationToken ct) =>
        {
            var patient = await patientService.GetPatientByIdAsync(id, ct);
            if (patient is null)
            {
                return Results.NotFound(new { message = $"Patient with ID '{id}' was not found." });
            }

            return Results.Ok(patient);
        })
        .WithName("GetPatientById")
        .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated);

        // 3. GetByNationalCode (Staff & Admin)
        group.MapGet("/national-code/{nationalCode}", async (string nationalCode, IPatientService patientService, CancellationToken ct) =>
        {
            var patient = await patientService.GetPatientByNationalCodeAsync(nationalCode, ct);
            if (patient is null)
            {
                return Results.NotFound(new { message = $"Patient with national code '{nationalCode}' was not found." });
            }

            return Results.Ok(patient);
        })
        .WithName("GetPatientByNationalCode")
        .RequireAuthorization(AuthorizationPolicies.RequireStaff);

        // 4. Create Patient (Patient registration / Receptionist / Admin)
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
        })
        .WithName("CreatePatient")
        .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated);

        // 5. Update Patient (Patient self-update, Receptionist, Admin)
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
        })
        .WithName("UpdatePatient")
        .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated);

        // 6. Delete Patient (Admin only)
        group.MapDelete("/{id:guid}", async (Guid id, IPatientService patientService, CancellationToken ct) =>
        {
            bool deleted = await patientService.DeletePatientAsync(id, ct);
            if (!deleted)
            {
                return Results.NotFound(new { message = $"Patient with ID '{id}' was not found." });
            }

            return Results.NoContent();
        })
        .WithName("DeletePatient")
        .RequireAuthorization(AuthorizationPolicies.RequireAdmin);

        // 7. ADO.NET High-Performance Report (Doctor, Admin)
        group.MapGet("/reports/ado", async (IPatientReportService reportService, CancellationToken ct) =>
        {
            var report = await reportService.GetHighPerformancePatientReportAsync(ct);
            return Results.Ok(report);
        })
        .WithName("GetAdoPatientReport")
        .RequireAuthorization(AuthorizationPolicies.RequireDoctorOrAdmin);
    }
}

