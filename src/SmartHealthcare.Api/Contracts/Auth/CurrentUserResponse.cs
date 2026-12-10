namespace SmartHealthcare.Api.Contracts.Auth;

public sealed record CurrentUserResponse(
    Guid UserId,
    string Email,
    string Role,
    bool IsActive,
    Guid? PatientId,
    Guid? DoctorId);
