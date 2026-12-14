using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.Validators;
using FluentValidation.TestHelper;

namespace AlertIntake.Application.UnitTests.Logs;

public sealed class LogOptionsValidatorTests
{
    [Fact]
    public void GivenDefaults_WhenValidate_ThenNoErrors()
    {
        // Act
        var result = _sut.TestValidate(new LogOptions());

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void GivenNegativeWindows_WhenValidate_ThenWindowError()
    {
        // Act
        var result = _sut.TestValidate(new LogOptions { WindowBefore = TimeSpan.FromMinutes(-1), WindowAfter = TimeSpan.FromMinutes(-1) });

        // Assert
        result.ShouldHaveValidationErrorFor(options => options.WindowBefore).WithErrorCode(LogErrors.WindowNegativeCode);
        result.ShouldHaveValidationErrorFor(options => options.WindowAfter).WithErrorCode(LogErrors.WindowNegativeCode);
    }

    #region Arrange

    private readonly LogOptionsValidator _sut = new();

    #endregion
}
