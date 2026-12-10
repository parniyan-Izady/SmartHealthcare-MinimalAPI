using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using SmartHealthcare.Application.Common.Interfaces;
using SmartHealthcare.Application.Features.Appointments.Commands.RescheduleAppointment;
using SmartHealthcare.Application.Repositories;
using SmartHealthcare.Domain.Entities;
using SmartHealthcare.Domain.Enums;
using SmartHealthcare.Domain.Exceptions;
using SmartHealthcare.Domain.ValueObjects;
using Xunit;

namespace SmartHealthcare.Application.UnitTests.Features.Appointments.Commands.RescheduleAppointment;

public class RescheduleAppointmentCommandHandlerTests
{
    private readonly Mock<IAppointmentRepository> _appointmentRepositoryMock = new();
    private readonly Mock<IDoctorRepository> _doctorRepositoryMock = new();
    private readonly Mock<ICurrentUserService> _currentUserServiceMock = new();
    private readonly Mock<ILogger<RescheduleAppointmentCommandHandler>> _loggerMock = new();
    private readonly RescheduleAppointmentCommandHandler _handler;

    public RescheduleAppointmentCommandHandlerTests()
    {
        _handler = new RescheduleAppointmentCommandHandler(
            _appointmentRepositoryMock.Object,
            _doctorRepositoryMock.Object,
            _currentUserServiceMock.Object,
            _loggerMock.Object);
    }

    [Fact]
    public async Task Handle_WhenAuthorizedAndSlotIsAvailable_ShouldRescheduleAppointment()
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

        var targetDate = GetNextDayOfWeek(DayOfWeek.Monday);
        doctor.AddSchedule(DayOfWeek.Monday, new TimeSlot(TimeSpan.FromHours(9), TimeSpan.FromHours(13), 30));

        var initialStart = targetDate.AddHours(9);
        var newStart = targetDate.AddHours(10);
        var patientId = Guid.NewGuid();

        var appointment = new Appointment(
            patientId,
            doctor.Id,
            new DateTimeRange(initialStart, initialStart.AddMinutes(30)),
            "Checkup");
        appointment.MarkNeedsRescheduling("Doctor time-off");

        _currentUserServiceMock.Setup(x => x.UserId).Returns(Guid.NewGuid());
        _currentUserServiceMock.Setup(x => x.IsInRole(UserRole.SuperAdmin, UserRole.Admin, UserRole.Receptionist)).Returns(false);
        _currentUserServiceMock.Setup(x => x.PatientId).Returns(patientId);

        _appointmentRepositoryMock
            .Setup(x => x.GetWithDetailsAsync(appointment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        _doctorRepositoryMock
            .Setup(x => x.GetWithSchedulesAndTimeOffsAsync(doctor.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doctor);

        _appointmentRepositoryMock
            .Setup(x => x.GetDoctorAppointmentsForDateAsync(doctor.Id, newStart, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Appointment> { appointment });

        var result = await _handler.Handle(new RescheduleAppointmentCommand(appointment.Id, newStart), CancellationToken.None);

        result.Should().NotBeNull();
        result!.Status.Should().Be(nameof(AppointmentStatus.Scheduled));
        result.StartUtc.Should().Be(newStart);
        _appointmentRepositoryMock.Verify(x => x.Update(appointment), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenAnotherAppointmentConflicts_ShouldThrowDoctorScheduleConflictException()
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

        var targetDate = GetNextDayOfWeek(DayOfWeek.Monday);
        doctor.AddSchedule(DayOfWeek.Monday, new TimeSlot(TimeSpan.FromHours(9), TimeSpan.FromHours(13), 30));

        var initialStart = targetDate.AddHours(9);
        var conflictingStart = targetDate.AddHours(10);
        var patientId = Guid.NewGuid();

        var appointment = new Appointment(
            patientId,
            doctor.Id,
            new DateTimeRange(initialStart, initialStart.AddMinutes(30)),
            "Checkup");

        var otherAppointment = new Appointment(
            Guid.NewGuid(),
            doctor.Id,
            new DateTimeRange(conflictingStart, conflictingStart.AddMinutes(30)),
            "Other");

        _currentUserServiceMock.Setup(x => x.UserId).Returns(Guid.NewGuid());
        _currentUserServiceMock.Setup(x => x.IsInRole(UserRole.SuperAdmin, UserRole.Admin, UserRole.Receptionist)).Returns(true);

        _appointmentRepositoryMock
            .Setup(x => x.GetWithDetailsAsync(appointment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(appointment);

        _doctorRepositoryMock
            .Setup(x => x.GetWithSchedulesAndTimeOffsAsync(doctor.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doctor);

        _appointmentRepositoryMock
            .Setup(x => x.GetDoctorAppointmentsForDateAsync(doctor.Id, conflictingStart, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Appointment> { otherAppointment });

        var act = () => _handler.Handle(new RescheduleAppointmentCommand(appointment.Id, conflictingStart), CancellationToken.None);

        await act.Should().ThrowAsync<DoctorScheduleConflictException>();
    }

    private static DateTime GetNextDayOfWeek(DayOfWeek dayOfWeek)
    {
        var date = DateTime.UtcNow.Date.AddDays(1);
        while (date.DayOfWeek != dayOfWeek)
        {
            date = date.AddDays(1);
        }
        return date;
    }
}
