using System.Text;
using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Services;
using AlertIntake.Application.Logs.Services.Implementations;
using NSubstitute;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Logs;

public sealed class LogTrimmerTests
{
    [Fact]
    public void GivenMoreEntriesThanMaxLines_WhenTrim_ThenKeepsNewestAndMarksTruncated()
    {
        // Arrange
        var entries = Enumerable.Range(0, 5).Select(i => CreateLogEntry($"m{i}", secondsAfter: i)).ToArray();

        // Act
        var result = CreateLogTrimmer(maxLines: 2).Trim(entries);

        // Assert
        result.Entries.Select(entry => entry.Message).ShouldBe(["m4", "m3"]);
        result.Truncated.ShouldBeTrue();
    }

    [Fact]
    public void GivenLineOverMaxLength_WhenTrim_ThenLineCutAndMarkedTruncated()
    {
        // Act
        var result = CreateLogTrimmer(maxLineLength: 10).Trim([CreateLogEntry(new string('x', 50))]);

        // Assert
        result.Entries.ShouldHaveSingleItem().Message.ShouldBe(new string('x', 10));
        result.Truncated.ShouldBeTrue();
    }

    [Fact]
    public void GivenTotalOverMaxBytes_WhenTrim_ThenStaysWithinLimitAndMarkedTruncated()
    {
        // Arrange: each message has 10 characters but 20 bytes in UTF-8
        var entries = Enumerable.Range(0, 5).Select(i => CreateLogEntry(new string('ż', 10), secondsAfter: i)).ToArray();

        // Act
        var result = CreateLogTrimmer(maxBytes: 50).Trim(entries);

        // Assert
        result.Entries.Count.ShouldBe(2);
        result.Entries.Sum(entry => Encoding.UTF8.GetByteCount(entry.Message)).ShouldBeLessThanOrEqualTo(50);
        result.Truncated.ShouldBeTrue();
    }

    [Fact]
    public void GivenEntriesWithinLimits_WhenTrim_ThenAllKeptNewestFirstAndNotTruncated()
    {
        // Act
        var result = CreateLogTrimmer().Trim([CreateLogEntry("old"), CreateLogEntry("new", secondsAfter: 1)]);

        // Assert
        result.Entries.Select(entry => entry.Message).ShouldBe(["new", "old"]);
        result.Truncated.ShouldBeFalse();
    }

    [Fact]
    public void GivenNoEntries_WhenTrim_ThenEmptyAndNotTruncated()
    {
        // Act
        var result = CreateLogTrimmer().Trim([]);

        // Assert
        result.Entries.ShouldBeEmpty();
        result.Truncated.ShouldBeFalse();
    }

    #region Arrange

    private static LogEntryDto CreateLogEntry(string message, int secondsAfter = 0)
        => new(new DateTimeOffset(2026, 12, 12, 10, 0, secondsAfter, TimeSpan.Zero), "Error", message);

    private static LogTrimmer CreateLogTrimmer(int maxLines = 200, int maxLineLength = 2_000, int maxBytes = 32_768)
    {
        var logLimitsConfigurationProvider = Substitute.For<ILogLimitsConfigurationProvider>();
        logLimitsConfigurationProvider.GetMaxLines().Returns(maxLines);
        logLimitsConfigurationProvider.GetMaxLineLength().Returns(maxLineLength);
        logLimitsConfigurationProvider.GetMaxBytes().Returns(maxBytes);
        return new LogTrimmer(logLimitsConfigurationProvider);
    }

    #endregion
}
