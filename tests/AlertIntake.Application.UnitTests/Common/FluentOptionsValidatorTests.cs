using AlertIntake.Application.Common.Validators;
using AlertIntake.Application.Logs;
using FluentValidation;
using FluentValidation.Results;
using NSubstitute;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Common;

public sealed class FluentOptionsValidatorTests
{
    [Fact]
    public void GivenValidOptions_WhenValidate_ThenSucceeds()
    {
        // Arrange
        _validator.Validate(_options).Returns(new ValidationResult());

        // Act
        var result = _sut.Validate(null, _options);

        // Assert
        result.Succeeded.ShouldBeTrue();
    }

    [Fact]
    public void GivenInvalidOptions_WhenValidate_ThenFailsWithMessages()
    {
        // Arrange
        _validator.Validate(_options).Returns(new ValidationResult([new ValidationFailure("MaxLines", "too small")]));

        // Act
        var result = _sut.Validate(null, _options);

        // Assert
        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldBe("too small");
    }

    #region Arrange

    private readonly LogOptions _options = new();
    private readonly IValidator<LogOptions> _validator = Substitute.For<IValidator<LogOptions>>();
    private readonly FluentOptionsValidator<LogOptions> _sut;

    public FluentOptionsValidatorTests()
    {
        _sut = new FluentOptionsValidator<LogOptions>(_validator);
    }

    #endregion
}
