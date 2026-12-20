using AlertIntake.Application.Logs;
using AlertIntake.Infrastructure.Logs;
using AlertIntake.Infrastructure.Logs.Validators;
using FluentValidation.TestHelper;

namespace AlertIntake.Infrastructure.UnitTests.Logs;

public sealed class LogOptionsValidatorTests
{
    [Fact]
    public void GivenDefaultOptions_WhenValidate_ThenNoErrors()
    {
        // Act
        var result = _logOptionsValidator.TestValidate(new LogOptions());

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void GivenNegativeWindowBefore_WhenValidate_ThenWindowError()
    {
        // Act
        var result = _logOptionsValidator.TestValidate(new LogOptions { WindowBefore = TimeSpan.FromMinutes(-1) });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.WindowBefore)
            .WithErrorCode(LogErrors.WindowNegativeCode);
    }

    [Fact]
    public void GivenNegativeWindowAfter_WhenValidate_ThenWindowError()
    {
        // Act
        var result = _logOptionsValidator.TestValidate(new LogOptions { WindowAfter = TimeSpan.FromMinutes(-1) });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.WindowAfter)
            .WithErrorCode(LogErrors.WindowNegativeCode);
    }

    #region Arrange

    private readonly LogOptionsValidator _logOptionsValidator = new();

    #endregion
}
