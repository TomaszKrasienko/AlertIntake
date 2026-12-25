using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.CodeAnalysis;

public sealed class ToolBudgetTests
{
    [Fact]
    public void GivenCallWithinLimit_WhenUseCall_ThenReturnsTrueAndIsNotExhausted()
    {
        // Arrange
        var toolBudget = new ToolBudget(maxCalls: 1, maxBytes: 100);

        // Act
        var allowed = toolBudget.TryUseCall();

        // Assert
        allowed.ShouldBeTrue();
        toolBudget.Exhausted.ShouldBeFalse();
    }

    [Fact]
    public void GivenLimitReached_WhenUseCall_ThenReturnsFalseAndIsExhausted()
    {
        // Arrange
        var toolBudget = new ToolBudget(maxCalls: 1, maxBytes: 100);
        toolBudget.TryUseCall();

        // Act
        var allowed = toolBudget.TryUseCall();

        // Assert
        allowed.ShouldBeFalse();
        toolBudget.Exhausted.ShouldBeTrue();
    }

    [Fact]
    public void GivenTooManyBytes_WhenConsume_ThenReturnsFalseAndIsExhausted()
    {
        // Arrange
        var toolBudget = new ToolBudget(maxCalls: 1, maxBytes: 3);

        // Act
        var allowed = toolBudget.TryConsume("żż");

        // Assert
        allowed.ShouldBeFalse();
        toolBudget.Exhausted.ShouldBeTrue();
    }
}
