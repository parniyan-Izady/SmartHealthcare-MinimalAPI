namespace SmartHealthcare.Application.DTOs.Patient;

public record UpdatePatientRequest(
    string PhoneNumber,
    string? MedicalInsuranceNumber
);
