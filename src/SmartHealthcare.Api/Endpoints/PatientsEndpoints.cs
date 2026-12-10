using MediatR;
using SmartHealthcare.Api.Auth;
using SmartHealthcare.Api.Contracts.Patients;
using SmartHealthcare.Api.Filters;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Features.Patients.Commands.CreatePatient;
using SmartHealthcare.Application.Features.Patients.Queries.GetAllPatients;
using SmartHealthcare.Application.Features.Patients.Queries.GetPatientById;
using SmartHealthcare.Application.Features.Patients.Queries.GetPatientReports;
using SmartHealthcare.Application.Features.Patients.Queries.GetPatientsCount;
using SmartHealthcare.Application.Mappings;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Api.Endpoints;

public static class PatientsEndpoints
{
    public static RouteGroupBuilder MapPatientsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/patients")
            .WithTags("Patients")
            .RequireAuthorization(AuthorizationPolicies.RequireAuthenticated);

        group.MapGet("/", GetAllAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireReceptionOrAdmin)
            .WithName("GetAllPatients")
            .Produces<IReadOnlyList<PatientResponse>>(StatusCodes.Status200OK);

        group.MapGet("/count", GetCountAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireReceptionOrAdmin)
            .WithName("GetPatientsCount")
            .Produces<PatientsCountResponse>(StatusCodes.Status200OK);

        group.MapGet("/reports", GetReportsAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireStaff)
            .WithName("GetPatientReports")
            .Produces<IReadOnlyList<PatientReportDto>>(StatusCodes.Status200OK);

        group.MapGet("/national-code/{nationalCode}", GetByNationalCodeAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireReceptionOrAdmin)
            .WithName("GetPatientByNationalCode")
            .Produces<PatientResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id:guid}", GetByIdAsync)
            .AddEndpointFilter<PatientAccessFilter>()
            .WithName("GetPatientById")
            .Produces<PatientResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .RequireAuthorization(AuthorizationPolicies.RequireReceptionOrAdmin)
            .WithName("CreatePatient")
            .AddEndpointFilter<ValidationFilter<CreatePatientCommand>>()
            .Produces<PatientResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        return group;
    }

    private static async Task<IResult> GetAllAsync(ISender sender, CancellationToken ct)
    {
        var patients = await sender.Send(new GetAllPatientsQuery(), ct);
        return TypedResults.Ok(patients);
    }

    private static async Task<IResult> GetCountAsync(ISender sender, CancellationToken ct)
    {
        var count = await sender.Send(new GetPatientsCountQuery(), ct);
        return TypedResults.Ok(new PatientsCountResponse(count));
    }

    private static async Task<IResult> GetReportsAsync(
        string? searchTerm,
        Guid? doctorId,
        ICurrentUserService currentUserService,
        ISender sender,
        CancellationToken ct)
    {
        var effectiveDoctorId = currentUserService.IsInRole(UserRole.Doctor) &&
                                !currentUserService.IsInRole(UserRole.SuperAdmin, UserRole.Admin, UserRole.Receptionist)
            ? currentUserService.DoctorId
            : doctorId;

        var reports = await sender.Send(new GetPatientReportsQuery(searchTerm, effectiveDoctorId), ct);
        return TypedResults.Ok(reports);
    }

    private static async Task<IResult> GetByNationalCodeAsync(
        string nationalCode,
        IPatientRepository patientRepository,
        CancellationToken ct)
    {
        var patient = await patientRepository.GetByNationalCodeAsync(nationalCode, ct);
        return patient is null ? TypedResults.NotFound() : TypedResults.Ok(patient.ToResponse());
    }

    private static async Task<IResult> GetByIdAsync(Guid id, ISender sender, CancellationToken ct)
    {
        var patient = await sender.Send(new GetPatientByIdQuery(id), ct);
        return patient is null ? TypedResults.NotFound() : TypedResults.Ok(patient);
    }

    private static async Task<IResult> CreateAsync(CreatePatientCommand command, ISender sender, CancellationToken ct)
    {
        var created = await sender.Send(command, ct);
        return TypedResults.CreatedAtRoute(created, "GetPatientById", new { id = created.Id });
    }
}
