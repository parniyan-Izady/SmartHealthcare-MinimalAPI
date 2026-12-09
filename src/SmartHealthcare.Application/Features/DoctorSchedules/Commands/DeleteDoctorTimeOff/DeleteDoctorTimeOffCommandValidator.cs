using FluentValidation;

namespace SmartHealthcare.Application.Features.DoctorSchedules.Commands.DeleteDoctorTimeOff;

public class DeleteDoctorTimeOffCommandValidator : AbstractValidator<DeleteDoctorTimeOffCommand>
{
    public DeleteDoctorTimeOffCommandValidator()
    {
        RuleFor(x => x.DoctorId)
            .NotEmpty().WithMessage("Doctor ID is required.");

        RuleFor(x => x.TimeOffId)
            .NotEmpty().WithMessage("Time-off ID is required.");
    }
}
