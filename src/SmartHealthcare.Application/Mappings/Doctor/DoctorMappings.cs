using SmartHealthcare.Application.DTOs.Doctor;
using SmartHealthcare.Application.DTOs.Identity;
using SmartHealthcare.Domain.Entities;

namespace SmartHealthcare.Application.Mappings.Doctor;

public static class DoctorMappings
{
    public static Domain.Entities.Doctor ToEntity(this CreateDoctorRequest request, Guid userId)
    {
        return new Domain.Entities.Doctor(
            userId,
            request.MedicalLicenseNumber,
            request.MedicalSpecialty,
            request.ConsultationFee,
            request.OfficeAddress);
    }

    public static DoctorResponse ToResponse(this Domain.Entities.Doctor doctor, UserDetailsDto? user)
    {
        return new DoctorResponse(
            doctor.Id,
            doctor.UserId,
            user?.FullName ?? "Unknown",
            user?.Email ?? string.Empty,
            doctor.MedicalLicenseNumber,
            doctor.MedicalSpecialty,
            doctor.ConsultationFee,
            doctor.OfficeAddress,
            user?.IsActive ?? true);
    }

    public static DoctorResponse ToResponse(this SmartHealthcare.Domain.Entities.Doctor doctor, string fullName, string email, bool isActive = true)
    {
        return new DoctorResponse(
            doctor.Id,
            doctor.UserId,
            fullName,
            email,
            doctor.MedicalLicenseNumber,
            doctor.MedicalSpecialty,
            doctor.ConsultationFee,
            doctor.OfficeAddress,
            isActive);
    }
}
