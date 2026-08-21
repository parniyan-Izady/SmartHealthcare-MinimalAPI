namespace SmartHealthcare.Application.DTOs.MedicalRecord;

public record UpdateMedicalRecordRequest(
    string Diagnosis,
    string PrescriptionNotes,
    string? TreatmentPlan
);
