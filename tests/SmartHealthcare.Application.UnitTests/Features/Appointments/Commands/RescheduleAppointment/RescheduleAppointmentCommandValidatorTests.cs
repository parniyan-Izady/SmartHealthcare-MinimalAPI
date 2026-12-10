using FluentValidation.TestHelper;
using SmartHealthcare.Application.Features.Appointments.Commands.RescheduleAppointment;
using Xunit;

namespace SmartHealthcare.Application.UnitTests.Features.Appointments.Commands.RescheduleAppointment;

public class RescheduleAppointmentCommandValidatorTests
{
    private readonly RescheduleAppointmentCommandValidator _validator = new();

    [Fact]
    public void Validate_WhenIdIsEmpty_ShouldHaveValidationError()
    {
        var command = new RescheduleAppointmentCommand(Guid.Empty, DateTime.UtcNow.AddDays(1));
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.Id);
    }

    [Fact]
    public void Validate_WhenNewStartTimeIsInPast_ShouldHaveValidationError()
    {
        var command = new RescheduleAppointmentCommand(Guid.NewGuid(), DateTime.UtcNow.AddHours(-1));
        var result = _validator.TestValidate(command);
        result.ShouldHaveValidationErrorFor(x => x.NewStartTimeUtc);
    }

    [Fact]
    public void Validate_WhenCommandIsValid_ShouldNotHaveAnyErrors()
    {
        var command = new RescheduleAppointmentCommand(Guid.NewGuid(), DateTime.UtcNow.AddDays(1));
        var result = _validator.TestValidate(command);
        result.ShouldNotHaveAnyValidationErrors();
    }
}
