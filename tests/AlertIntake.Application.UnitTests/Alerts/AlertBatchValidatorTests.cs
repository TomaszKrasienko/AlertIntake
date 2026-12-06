using AlertIntake.Application.Alerts;
using AlertIntake.Application.Alerts.DTOs;
using AlertIntake.Application.Alerts.DTOs.Validators;
using AlertIntake.Application.Alerts.Enums;
using FluentValidation.TestHelper;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Alerts;

public sealed class AlertBatchValidatorTests
{
    [Fact]
    public void GivenBatchWithValidAlerts_WhenValidate_ThenIsValid()
    {
        // Arrange
        var batch = new AlertBatchDto([Alert("a"), Alert("b")]);

        // Act
        var result = _sut.Validate(batch);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void GivenEmptyBatch_WhenValidate_ThenAlertsError()
    {
        // Arrange
        var batch = new AlertBatchDto([]);

        // Act
        var result = _sut.TestValidate(batch);

        // Assert
        result.ShouldHaveValidationErrorFor(b => b.Alerts)
            .WithErrorCode(AlertErrors.BatchEmptyCode);
    }

    [Fact]
    public void GivenBatchLargerThanLimit_WhenValidate_ThenAlertsError()
    {
        // Arrange
        var batch = new AlertBatchDto(Enumerable.Range(0, AlertBatchValidator.MaxAlerts + 1).Select(i => Alert($"fp{i}")).ToList());

        // Act
        var result = _sut.TestValidate(batch);

        // Assert
        result.ShouldHaveValidationErrorFor(b => b.Alerts)
            .WithErrorCode(AlertErrors.BatchTooLargeCode);
    }

    [Fact]
    public void GivenOneInvalidAlertInBatch_WhenValidate_ThenErrorPointsToThatAlert()
    {
        // Arrange
        var batch = new AlertBatchDto([Alert("a"), Alert("")]);

        // Act
        var result = _sut.TestValidate(batch);

        // Assert
        result.ShouldHaveValidationErrorFor("Alerts[1].Fingerprint")
            .WithErrorCode(AlertErrors.FingerprintRequiredCode);
    }

    #region Arrange

    private readonly AlertBatchValidator _sut = new();

    private static IncomingAlertDto Alert(string fingerprint) =>
        new(fingerprint, AlertStatus.Firing, new Dictionary<string, string>(StringComparer.Ordinal), new Dictionary<string, string>(StringComparer.Ordinal),
            DateTimeOffset.UnixEpoch, null);

    #endregion
}
