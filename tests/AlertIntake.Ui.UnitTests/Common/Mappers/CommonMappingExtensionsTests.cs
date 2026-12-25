using System.Net;
using AlertIntake.Ui.Common.DTOs;
using AlertIntake.Ui.Common.Mappers;
using Shouldly;

namespace AlertIntake.Ui.UnitTests.Common.Mappers;

public sealed class CommonMappingExtensionsTests
{
    [Fact]
    public void GivenProblemWithCode_WhenToErrorDto_ThenReturnsProblemCodeAndDetailWithoutFieldErrors()
    {
        // Arrange
        var problem = new ProblemResponseDto("Title", "Alert was not found.", "incidents.not_found", null);

        // Act
        var error = problem.ToErrorDto(HttpStatusCode.NotFound, "fallback");

        // Assert
        error.Code.ShouldBe("incidents.not_found");
        error.Message.ShouldBe("Alert was not found.");
        error.Details.ShouldBeEmpty();
    }

    [Fact]
    public void GivenProblemWithoutCode_WhenToErrorDto_ThenReturnsFallbackCodeAndMessageWithStatusCode()
    {
        // Arrange
        var problem = new ProblemResponseDto("Title", "Detail", null, null);

        // Act
        var error = problem.ToErrorDto(HttpStatusCode.InternalServerError, "fallback");

        // Assert
        error.Code.ShouldBe("fallback");
        error.Message.ShouldContain("500");
    }
}
