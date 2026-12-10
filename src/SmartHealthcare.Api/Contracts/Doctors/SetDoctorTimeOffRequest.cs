namespace SmartHealthcare.Api.Contracts.Doctors;

public sealed record SetDoctorTimeOffRequest(
    DateTime DateUtc,
    string? Reason = null);
