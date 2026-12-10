using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Api.Filters;

public sealed class DoctorOwnershipFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var currentUser = context.HttpContext.RequestServices.GetRequiredService<ICurrentUserService>();

        if (currentUser.IsInRole(UserRole.SuperAdmin, UserRole.Admin))
        {
            return await next(context);
        }

        if (!TryGetRouteGuid(context.HttpContext, "id", out var doctorId))
        {
            return TypedResults.NotFound();
        }

        if (!currentUser.DoctorId.HasValue || currentUser.DoctorId.Value != doctorId)
        {
            var logger = context.HttpContext.RequestServices
                .GetRequiredService<ILogger<DoctorOwnershipFilter>>();

            logger.LogWarning(
                "[IDOR_BLOCKED: 403->404] User {UserId} (DoctorId: {CallerDoctorId}) attempted unauthorized access to Doctor {TargetDoctorId} on {Path}.",
                currentUser.UserId, currentUser.DoctorId, doctorId, context.HttpContext.Request.Path);

            return TypedResults.NotFound();
        }

        return await next(context);
    }

    private static bool TryGetRouteGuid(HttpContext httpContext, string routeKey, out Guid id)
    {
        id = Guid.Empty;
        return httpContext.Request.RouteValues.TryGetValue(routeKey, out var raw)
               && Guid.TryParse(raw?.ToString(), out id)
               && id != Guid.Empty;
    }
}

public sealed class PatientAccessFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var currentUser = context.HttpContext.RequestServices.GetRequiredService<ICurrentUserService>();

        if (currentUser.IsInRole(UserRole.SuperAdmin, UserRole.Admin, UserRole.Receptionist))
        {
            return await next(context);
        }

        if (!context.HttpContext.Request.RouteValues.TryGetValue("id", out var raw)
            || !Guid.TryParse(raw?.ToString(), out var targetPatientId)
            || targetPatientId == Guid.Empty)
        {
            return TypedResults.NotFound();
        }

        if (currentUser.IsInRole(UserRole.Patient))
        {
            if (currentUser.PatientId.HasValue && currentUser.PatientId.Value == targetPatientId)
            {
                return await next(context);
            }
        }
        else if (currentUser.IsInRole(UserRole.Doctor) && currentUser.DoctorId.HasValue)
        {
            var appointmentRepository = context.HttpContext.RequestServices
                .GetRequiredService<IAppointmentRepository>();

            var (_, totalCount) = await appointmentRepository.GetPagedAppointmentsAsync(
                doctorId: currentUser.DoctorId.Value,
                patientId: targetPatientId,
                status: null,
                fromDateUtc: null,
                toDateUtc: null,
                page: 1,
                pageSize: 1,
                sortBy: null,
                sortOrder: null,
                cancellationToken: context.HttpContext.RequestAborted);

            if (totalCount > 0)
            {
                return await next(context);
            }
        }

        var logger = context.HttpContext.RequestServices
            .GetRequiredService<ILogger<PatientAccessFilter>>();

        logger.LogWarning(
            "[IDOR_BLOCKED: 403->404] User {UserId} (Role: {Role}) attempted unauthorized access to Patient {TargetPatientId} on {Path}.",
            currentUser.UserId, currentUser.Role, targetPatientId, context.HttpContext.Request.Path);

        return TypedResults.NotFound();
    }
}
