using SmartHealthcare.Application.Common.CQRS;

namespace SmartHealthcare.Application.Features.DoctorSchedules.Commands.DeleteDoctorTimeOff;

public record DeleteDoctorTimeOffCommand(Guid DoctorId, Guid TimeOffId) : ICommand<bool>;
