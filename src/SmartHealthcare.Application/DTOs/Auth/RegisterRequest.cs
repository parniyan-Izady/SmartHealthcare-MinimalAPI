using SmartHealthcare.Domain.Enums;

namespace SmartHealthcare.Application.DTOs.Auth;

public record RegisterRequest(
    string FirstName,
    string LastName,
    string Email,
    string Password,
    string NationalCode,
    DateTime DateOfBirth,
    Gender Gender,
    string? PhoneNumber = null,
    string? MedicalInsuranceNumber = null,
    string? BloodGroup = null
);

