using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Api.Contracts.Staff;

public sealed record UpdateStaffRequest(string Email, string PhoneNumber, UserRole Role);
