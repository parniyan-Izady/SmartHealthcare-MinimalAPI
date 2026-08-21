namespace SmartHealthcare.Application.DTOs.MedicalRecord;

public record CreateMedicalRecordRequest(
    Guid PatientId,
    Guid DoctorId,
    string Diagnosis,
    string PrescriptionNotes,
    string? TreatmentPlan
);
