using AlertIntake.Application.Incidents;
using AlertIntake.Application.Incidents.Enums;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Incidents;

public sealed class LogEvidenceTests
{
    [Fact]
    public void GivenEntries_WhenCollected_ThenReturnsCollectedEvidenceWithEntriesTruncatedFlagAndTime()
    {
        // Arrange
        var entry = new EvidenceEntry(_now, "Error", "boom");

        // Act
        var evidence = LogEvidence.Collected([entry], truncated: true, _now);

        // Assert
        evidence.Status.ShouldBe(EvidenceStatus.Collected);
        evidence.Entries.ShouldHaveSingleItem().ShouldBe(entry);
        evidence.Truncated.ShouldBeTrue();
        evidence.Reason.ShouldBeNull();
        evidence.CollectedAt.ShouldBe(_now);
    }

    [Fact]
    public void GivenNoEntries_WhenCollected_ThenThrowsArgumentException()
    {
        // Act
        var exception = Record.Exception(() => LogEvidence.Collected([], truncated: false, _now));

        // Assert
        exception.ShouldBeOfType<ArgumentException>();
    }

    [Fact]
    public void GivenNothingFound_WhenNoLogsFound_ThenReturnsNoLogsFoundStatusWithTimeAndNoEntriesOrReason()
    {
        // Act
        var evidence = LogEvidence.NoLogsFound(_now);

        // Assert
        evidence.Status.ShouldBe(EvidenceStatus.NoLogsFound);
        evidence.Entries.ShouldBeEmpty();
        evidence.Reason.ShouldBeNull();
        evidence.CollectedAt.ShouldBe(_now);
    }

    [Fact]
    public void GivenReason_WhenNotCollectable_ThenReturnsNotCollectableStatusWithReasonAndNoEntries()
    {
        // Act
        var evidence = LogEvidence.NotCollectable("Label 'service' is missing.", _now);

        // Assert
        evidence.Status.ShouldBe(EvidenceStatus.NotCollectable);
        evidence.Entries.ShouldBeEmpty();
        evidence.Reason.ShouldBe("Label 'service' is missing.");
    }

    #region Arrange

    private readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    #endregion
}
