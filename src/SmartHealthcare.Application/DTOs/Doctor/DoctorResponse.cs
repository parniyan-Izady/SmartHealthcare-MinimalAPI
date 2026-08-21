namespace SmartHealthcare.Application.DTOs.Doctor;

public record DoctorResponse(
    Guid Id,
    Guid UserId,
    string FullName,
    string Email,
    string MedicalLicenseNumber,
    string MedicalSpecialty,
    decimal ConsultationFee,
    string OfficeAddress,
    bool IsActive
);
