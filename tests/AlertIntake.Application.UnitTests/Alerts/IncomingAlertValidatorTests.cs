using AlertIntake.Application.Alerts;
using AlertIntake.Application.Alerts.DTOs;
using AlertIntake.Application.Alerts.DTOs.Validators;
using AlertIntake.Application.Alerts.Enums;
using FluentValidation.TestHelper;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Alerts;

public sealed class IncomingAlertValidatorTests
{
    [Fact]
    public void GivenValidAlert_WhenValidate_ThenIsValid()
    {
        // Arrange
        var alert = ValidAlert();

        // Act
        var result = _sut.Validate(alert);

        // Assert
        result.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GivenBlankFingerprint_WhenValidate_ThenFingerprintError(string fingerprint)
    {
        // Arrange
        var alert = ValidAlert() with { Fingerprint = fingerprint };

        // Act
        var result = _sut.TestValidate(alert);

        // Assert
        result.ShouldHaveValidationErrorFor(a => a.Fingerprint)
            .WithErrorCode(AlertErrors.FingerprintRequiredCode);
    }

    [Fact]
    public void GivenFingerprintLongerThanLimit_WhenValidate_ThenFingerprintError()
    {
        // Arrange
        var alert = ValidAlert() with { Fingerprint = new string('a', IncomingAlertValidator.MaxFingerprintLength + 1) };

        // Act
        var result = _sut.TestValidate(alert);

        // Assert
        result.ShouldHaveValidationErrorFor(a => a.Fingerprint)
            .WithErrorCode(AlertErrors.FingerprintTooLongCode);
    }

    [Fact]
    public void GivenUndefinedStatus_WhenValidate_ThenStatusError()
    {
        // Arrange
        var alert = ValidAlert() with { Status = (AlertStatus)42 };

        // Act
        var result = _sut.TestValidate(alert);

        // Assert
        result.ShouldHaveValidationErrorFor(a => a.Status)
            .WithErrorCode(AlertErrors.StatusInvalidCode);
    }

    [Fact]
    public void GivenTooManyLabels_WhenValidate_ThenLabelsError()
    {
        // Arrange
        var labels = Enumerable.Range(0, IncomingAlertValidator.MaxLabels + 1).ToDictionary(i => $"k{i}", _ => "v", StringComparer.Ordinal);
        var alert = ValidAlert() with { Labels = labels };

        // Act
        var result = _sut.TestValidate(alert);

        // Assert
        result.ShouldHaveValidationErrorFor(a => a.Labels)
            .WithErrorCode(AlertErrors.LabelsOutOfLimitsCode);
    }

    [Fact]
    public void GivenAnnotationValueLongerThanLimit_WhenValidate_ThenAnnotationsError()
    {
        // Arrange
        var annotations = new Dictionary<string, string>(StringComparer.Ordinal) { ["description"] = new('x', IncomingAlertValidator.MaxValueLength + 1) };
        var alert = ValidAlert() with { Annotations = annotations };

        // Act
        var result = _sut.TestValidate(alert);

        // Assert
        result.ShouldHaveValidationErrorFor(a => a.Annotations)
            .WithErrorCode(AlertErrors.AnnotationsOutOfLimitsCode);
    }

    #region Arrange

    private readonly IncomingAlertValidator _sut = new();

    private static IncomingAlertDto ValidAlert() =>
        new("abc123", AlertStatus.Firing,
            new Dictionary<string, string>(StringComparer.Ordinal) { ["alertname"] = "High5xx" },
            new Dictionary<string, string>(StringComparer.Ordinal),
            new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
            "http://prometheus/graph");

    #endregion
}
