namespace SmartHealthcare.Api.Contracts.Doctors;

public sealed record UpdateDoctorRequest(
    string FirstName,
    string LastName,
    string MedicalSpecialty,
    decimal ConsultationFee,
    string OfficeAddress,
    string? PhoneNumber = null);
