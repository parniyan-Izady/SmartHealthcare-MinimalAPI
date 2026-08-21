namespace SmartHealthcare.Application.DTOs.Doctor;

public record UpdateDoctorRequest(
    string FirstName,
    string LastName,
    string MedicalSpecialty,
    decimal ConsultationFee,
    string OfficeAddress
);
