using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Api.Contracts.Auth;

public sealed record RegisterPatientRequest(
    string FirstName,
    string LastName,
    string Email,
    string Password,
    string? PhoneNumber = null,
    string? NationalCode = null,
    DateTime? DateOfBirth = null,
    Gender? Gender = null);
