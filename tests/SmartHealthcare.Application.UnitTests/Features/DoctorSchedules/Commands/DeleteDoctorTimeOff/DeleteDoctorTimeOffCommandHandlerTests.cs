using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using SmartHealthcare.Application.Common.Exceptions;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.Features.DoctorSchedules.Commands.DeleteDoctorTimeOff;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Domain.Enums;
using SmartHealthcare.Domain.ValueObjects;
using Xunit;

namespace SmartHealthcare.Application.UnitTests.Features.DoctorSchedules.Commands.DeleteDoctorTimeOff;

public class DeleteDoctorTimeOffCommandHandlerTests
{
    private readonly Mock<IDoctorRepository> _doctorRepositoryMock = new();
    private readonly Mock<ICurrentUserService> _currentUserServiceMock = new();
    private readonly Mock<ILogger<DeleteDoctorTimeOffCommandHandler>> _loggerMock = new();
    private readonly DeleteDoctorTimeOffCommandHandler _handler;

    public DeleteDoctorTimeOffCommandHandlerTests()
    {
        _handler = new DeleteDoctorTimeOffCommandHandler(
            _doctorRepositoryMock.Object,
            _currentUserServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_WhenOwnerDoctorRemovesTimeOff_ShouldReturnTrueAndUpdateDoctor()
    {
        var userId = Guid.NewGuid();
        var doctor = new Doctor(
            userId,
            "Ali",
            "Rezaei",
            new Email("ali@clinic.com"),
            new PhoneNumber("+989121234567"),
            new MedicalLicenseNumber("MED-100"),
            "Cardiology",
            new Money(2500000m),
            new Address("Tehran, ValiAsr"));

        var monday = DateTime.UtcNow.Date.AddDays(1);
        while (monday.DayOfWeek != DayOfWeek.Monday) monday = monday.AddDays(1);

        doctor.AddSchedule(DayOfWeek.Monday, new TimeSlot(TimeSpan.FromHours(9), TimeSpan.FromHours(13), 30));
        var timeOff = doctor.AddTimeOff(monday, "Conference");

        _currentUserServiceMock.Setup(x => x.UserId).Returns(userId);
        _currentUserServiceMock.Setup(x => x.IsInRole(UserRole.SuperAdmin, UserRole.Admin)).Returns(false);

        _doctorRepositoryMock
            .Setup(x => x.GetWithSchedulesAndTimeOffsAsync(doctor.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doctor);

        var result = await _handler.Handle(new DeleteDoctorTimeOffCommand(doctor.Id, timeOff.Id), CancellationToken.None);

        result.Should().BeTrue();
        doctor.IsOnTimeOff(monday).Should().BeFalse();
        _doctorRepositoryMock.Verify(x => x.Update(doctor), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenUnauthorizedUser_ShouldThrowDoctorNotFoundException()
    {
        var doctor = new Doctor(
            Guid.NewGuid(),
            "Ali",
            "Rezaei",
            new Email("ali@clinic.com"),
            new PhoneNumber("+989121234567"),
            new MedicalLicenseNumber("MED-100"),
            "Cardiology",
            new Money(2500000m),
            new Address("Tehran, ValiAsr"));

        _currentUserServiceMock.Setup(x => x.UserId).Returns(Guid.NewGuid());
        _currentUserServiceMock.Setup(x => x.IsInRole(UserRole.SuperAdmin, UserRole.Admin)).Returns(false);

        _doctorRepositoryMock
            .Setup(x => x.GetWithSchedulesAndTimeOffsAsync(doctor.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doctor);

        var act = () => _handler.Handle(new DeleteDoctorTimeOffCommand(doctor.Id, Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<DoctorNotFoundException>();
    }
}
