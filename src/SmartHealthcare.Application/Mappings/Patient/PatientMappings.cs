using SmartHealthcare.Application.DTOs.Patient;
using SmartHealthcare.Application.DTOs.Identity;
using SmartHealthcare.Domain.Entities;

namespace SmartHealthcare.Application.Mappings.Patient;

public static class PatientMappings
{
    public static PatientResponse ToResponse(this SmartHealthcare.Domain.Entities.Patient patient, UserDetailsDto? user)
    {
        return new PatientResponse(
            patient.Id,
            patient.UserId,
            user?.FullName ?? "Unknown",
            user?.Email ?? string.Empty,
            patient.NationalCode,
            patient.DateOfBirth,
            patient.Gender.ToString(),
            user?.PhoneNumber ?? string.Empty,
            patient.MedicalInsuranceNumber,
            patient.BloodGroup);
    }

    public static PatientResponse ToResponse(this SmartHealthcare.Domain.Entities.Patient patient, string fullName, string email, string phoneNumber)
    {
        return new PatientResponse(
            patient.Id,
            patient.UserId,
            fullName,
            email,
            patient.NationalCode,
            patient.DateOfBirth,
            patient.Gender.ToString(),
            phoneNumber,
            patient.MedicalInsuranceNumber,
            patient.BloodGroup);
    }
}
