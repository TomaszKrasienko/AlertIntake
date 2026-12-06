using AlertIntake.Application.Alerts;
using AlertIntake.Application.Alerts.DTOs;
using AlertIntake.Application.Alerts.Enums;
using AlertIntake.Application.Alerts.Services.Implementations;
using AlertIntake.Application.Incidents;
using FluentValidation;
using FluentValidation.Results;
using NSubstitute;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Alerts;

public sealed class AlertIntakeServiceTests
{
    [Fact]
    public void GivenFiringAlerts_WhenIntake_ThenCreatesIncidentPerAlert()
    {
        // Arrange
        var batch = new AlertBatchDto([Alert("a"), Alert("b")]);

        // Act
        var result = _sut.Intake(batch);

        // Assert
        result.AsT0.Created.ShouldBe(2);
        _repository.Received(2).TryAddOpen(Arg.Any<Incident>());
    }

    [Fact]
    public void GivenResolvedAlert_WhenIntake_ThenIgnoresIt()
    {
        // Arrange
        var batch = new AlertBatchDto([Alert("a", AlertStatus.Resolved)]);

        // Act
        var result = _sut.Intake(batch);

        // Assert
        result.AsT0.Ignored.ShouldBe(1);
        _repository.DidNotReceive().TryAddOpen(Arg.Any<Incident>());
    }

    [Fact]
    public void GivenOpenIncidentExists_WhenIntakeSameFingerprint_ThenCountsDuplicate()
    {
        // Arrange
        _repository.TryAddOpen(Arg.Any<Incident>()).Returns(false);
        var batch = new AlertBatchDto([Alert("a")]);

        // Act
        var result = _sut.Intake(batch);

        // Assert
        result.AsT0.Created.ShouldBe(0);
        result.AsT0.Duplicates.ShouldBe(1);
    }

    [Fact]
    public void GivenFiringAlert_WhenIntake_ThenIncidentIsOpenWithAlertFieldsAndClockTime()
    {
        // Arrange
        var batch = new AlertBatchDto([Alert("a")]);

        // Act
        _sut.Intake(batch);

        // Assert
        _repository.Received(1).TryAddOpen(Arg.Is<Incident>(i =>
            i.Fingerprint == "a" &&
            i.Status == IncidentStatus.Open &&
            i.CreatedAt == Now));
    }

    [Fact]
    public void GivenInvalidBatch_WhenIntake_ThenReturnsInvalidBatchErrorAndStoresNothing()
    {
        // Arrange
        _validator.Validate(Arg.Any<AlertBatchDto>())
            .Returns(new ValidationResult([new ValidationFailure("Alerts[0].Fingerprint", "required")]));
        var batch = new AlertBatchDto([Alert("")]);

        // Act
        var result = _sut.Intake(batch);

        // Assert
        result.IsT1.ShouldBeTrue();
        result.AsT1.Code.ShouldBe(AlertErrors.InvalidBatchCode);
        result.AsT1.Details.ShouldContainKey("Alerts[0].Fingerprint");
        _repository.DidNotReceive().TryAddOpen(Arg.Any<Incident>());
    }

    #region Arrange

    private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private readonly IIncidentRepository _repository = Substitute.For<IIncidentRepository>();
    private readonly IValidator<AlertBatchDto> _validator = Substitute.For<IValidator<AlertBatchDto>>();
    private readonly TimeProvider _clock = Substitute.For<TimeProvider>();
    private readonly AlertIntakeService _sut;

    public AlertIntakeServiceTests()
    {
        _clock.GetUtcNow().Returns(Now);
        _validator.Validate(Arg.Any<AlertBatchDto>()).Returns(new ValidationResult());
        _repository.TryAddOpen(Arg.Any<Incident>()).Returns(true);
        _sut = new AlertIntakeService(_repository, _validator, _clock);
    }

    private static IncomingAlertDto Alert(string fingerprint, AlertStatus status = AlertStatus.Firing) =>
        new(fingerprint, status, new Dictionary<string, string>(StringComparer.Ordinal), new Dictionary<string, string>(StringComparer.Ordinal),
            DateTimeOffset.UnixEpoch, null);

    #endregion
}
