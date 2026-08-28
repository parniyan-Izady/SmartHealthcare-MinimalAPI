using SmartHealthcare.Application.DTOs.Appointment;
using SmartHealthcare.Domain.Entities;

namespace SmartHealthcare.Application.Mappings.Appointment;

public static class AppointmentMappings
{
    public static Domain.Entities.Appointment ToEntity(this BookAppointmentRequest request)
    {
        return new Domain.Entities.Appointment(
            request.PatientId,
            request.DoctorId,
            request.StartTimeUtc,
            request.EndTimeUtc,
            request.ReasonForVisit);
    }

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
