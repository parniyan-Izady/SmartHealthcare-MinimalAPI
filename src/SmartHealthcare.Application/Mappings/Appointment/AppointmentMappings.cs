using SmartHealthcare.Application.DTOs.Appointment;

namespace SmartHealthcare.Application.Mappings.Appointment;

public static class AppointmentMappings
{
    public static AppointmentResponse ToResponse(this Domain.Entities.Appointment appointment, string patientName, string doctorName)
    {
        return new AppointmentResponse(
            appointment.Id,
            appointment.PatientId,
            patientName,
            appointment.DoctorId,
            doctorName,
            appointment.AppointmentStartUtc,
            appointment.AppointmentEndUtc,
            appointment.Status.ToString(),
            appointment.ReasonForVisit,
            appointment.CancellationReason);
    }
}
