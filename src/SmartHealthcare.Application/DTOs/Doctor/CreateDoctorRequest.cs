namespace SmartHealthcare.Application.DTOs.Doctor;

public record CreateDoctorRequest(
    string FirstName,
    string LastName,
    string Email,
    string Password,
    string MedicalLicenseNumber,
    string MedicalSpecialty,
    decimal ConsultationFee,
    string OfficeAddress
);
