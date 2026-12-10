namespace SmartHealthcare.Api.Contracts.Doctors;

public sealed record SetDoctorScheduleRequest(
    DayOfWeek DayOfWeek,
    TimeSpan StartTime,
    TimeSpan EndTime,
    int SlotDurationMinutes);
