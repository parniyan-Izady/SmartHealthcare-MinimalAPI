namespace SmartHealthcare.Application.DTOs.MedicalRecord;

public record MedicalRecordResponse(
    Guid Id,
    Guid PatientId,
    string PatientName,
    Guid DoctorId,
    string DoctorName,
    string Diagnosis,
    string PrescriptionNotes,
    string? TreatmentPlan,
    DateTime CreatedAtUtc
);
