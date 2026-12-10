using MediatR;
using SmartHealthcare.Api.Auth;
using SmartHealthcare.Api.Contracts.Common;
using SmartHealthcare.Api.Contracts.Staff;
using SmartHealthcare.Api.Filters;
using SmartHealthcare.Application.DTOs;
using SmartHealthcare.Application.Features.Staff.Commands.CreateStaff;
using SmartHealthcare.Application.Features.Staff.Commands.DeleteStaff;
using SmartHealthcare.Application.Features.Staff.Commands.ResetStaffPassword;
using SmartHealthcare.Application.Features.Staff.Commands.ToggleStaffStatus;
using SmartHealthcare.Application.Features.Staff.Commands.UpdateStaff;
using SmartHealthcare.Application.Features.Staff.Queries.GetStaffMemberById;
using SmartHealthcare.Application.Features.Staff.Queries.GetStaffMembers;
using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Api.Endpoints;

public static class StaffEndpoints
{
    public static RouteGroupBuilder MapStaffEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/staff")
            .WithTags("Staff")
            .RequireAuthorization(AuthorizationPolicies.RequireAdmin);

        group.MapGet("/", GetAllAsync)
            .WithName("GetStaffMembers")
            .Produces<List<StaffMemberDto>>(StatusCodes.Status200OK);

        group.MapGet("/{id:guid}", GetByIdAsync)
            .WithName("GetStaffMemberById")
            .Produces<StaffMemberDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .WithName("CreateStaffMember")
            .AddEndpointFilter<ValidationFilter<CreateStaffCommand>>()
            .Produces<CreatedIdResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPut("/{id:guid}", UpdateAsync)
            .WithName("UpdateStaffMember")
            .Produces<ApiMessageResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapDelete("/{id:guid}", DeleteAsync)
            .WithName("DeleteStaffMember")
            .Produces<ApiMessageResponse>(StatusCodes.Status200OK);

        group.MapPost("/{id:guid}/reset-password", ResetPasswordAsync)
            .WithName("ResetStaffPassword")
            .Produces<ApiMessageResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapPost("/{id:guid}/toggle-status", ToggleStatusAsync)
            .WithName("ToggleStaffStatus")
            .Produces<StaffStatusResponse>(StatusCodes.Status200OK);

        return group;
    }

    private static async Task<IResult> GetAllAsync(ISender sender, CancellationToken ct)
    {
        var staff = await sender.Send(new GetStaffMembersQuery(), ct);
        return TypedResults.Ok(staff);
    }

    private static async Task<IResult> GetByIdAsync(Guid id, ISender sender, CancellationToken ct)
    {
        var member = await sender.Send(new GetStaffMemberByIdQuery(id), ct);
        return TypedResults.Ok(member);
    }

    private static async Task<IResult> CreateAsync(CreateStaffCommand command, ISender sender, CancellationToken ct)
    {
        var id = await sender.Send(command, ct);
        return TypedResults.CreatedAtRoute(new CreatedIdResponse(id), "GetStaffMemberById", new { id });
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateStaffRequest request,
        ISender sender,
        CancellationToken ct)
    {
        await sender.Send(new UpdateStaffCommand(id, request.Email, request.PhoneNumber, request.Role), ct);
        return TypedResults.Ok(new ApiMessageResponse("Staff member updated successfully."));
    }

    private static async Task<IResult> DeleteAsync(Guid id, ISender sender, CancellationToken ct)
    {
        await sender.Send(new DeleteStaffCommand(id), ct);
        return TypedResults.Ok(new ApiMessageResponse("Staff member deleted successfully."));
    }

    private static async Task<IResult> ResetPasswordAsync(
        Guid id,
        ResetStaffPasswordRequest request,
        ISender sender,
        CancellationToken ct)
    {
        await sender.Send(new ResetStaffPasswordCommand(id, request.NewPassword), ct);
        return TypedResults.Ok(new ApiMessageResponse("Staff password reset successfully."));
    }

    private static async Task<IResult> ToggleStatusAsync(Guid id, ISender sender, CancellationToken ct)
    {
        var isActive = await sender.Send(new ToggleStaffStatusCommand(id), ct);
        return TypedResults.Ok(new StaffStatusResponse(isActive));
    }
}
