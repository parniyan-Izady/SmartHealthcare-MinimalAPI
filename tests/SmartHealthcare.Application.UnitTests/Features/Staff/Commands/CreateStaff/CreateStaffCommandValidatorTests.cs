using FluentValidation.TestHelper;
using SmartHealthcare.Application.Features.Staff.Commands.CreateStaff;
using SmartHealthcare.Domain.Enums;
using Xunit;

namespace SmartHealthcare.Application.UnitTests.Features.Staff.Commands.CreateStaff;

public class CreateStaffCommandValidatorTests
{
    private readonly CreateStaffCommandValidator _validator = new();

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("test@")]
    public void Validate_WhenEmailIsInvalid_ShouldHaveValidationError(string invalidEmail)
    {
        var command = new CreateStaffCommand(invalidEmail, "+12345678901", "Password123!", UserRole.Doctor);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("abc")]
    [InlineData("+9812")]
    public void Validate_WhenPhoneIsInvalid_ShouldHaveValidationError(string invalidPhone)
    {
        var command = new CreateStaffCommand("valid@test.com", invalidPhone, "Password123!", UserRole.Doctor);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.PhoneNumber);
    }

    [Fact]
    public void Validate_WhenRoleIsSuperAdmin_ShouldHaveValidationError()
    {
        var command = new CreateStaffCommand("admin@test.com", "+12345678901", "Password123!", UserRole.SuperAdmin);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Role)
              .WithErrorMessage("SuperAdmin accounts can only be provisioned directly via the database.");
    }

    [Theory]
    [InlineData(UserRole.Patient)]
    [InlineData(UserRole.Doctor)]
    public void Validate_WhenRoleIsNonStaff_ShouldHaveValidationError(UserRole invalidRole)
    {
        var command = new CreateStaffCommand("user@test.com", "+12345678901", "Password123!", invalidRole);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Role);
    }

    [Fact]
    public void Validate_WhenDataIsValid_ShouldNotHaveAnyValidationErrors()
    {
        var command = new CreateStaffCommand("staff@test.com", "+12345678901", "SecurePassword123!", UserRole.Receptionist);

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
