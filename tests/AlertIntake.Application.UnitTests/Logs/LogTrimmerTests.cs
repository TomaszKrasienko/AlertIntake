using System.Text;
using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Services.Implementations;
using Microsoft.Extensions.Options;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Logs;

public sealed class LogTrimmerTests
{
    [Fact]
    public void GivenMoreEntriesThanMaxLines_WhenTrim_ThenKeepsNewestAndMarksTruncated()
    {
        // Arrange
        var entries = Enumerable.Range(0, 5).Select(i => Entry($"m{i}", secondsAfter: i)).ToArray();

        // Act
        var result = Trimmer(maxLines: 2).Trim(entries);

        // Assert
        result.Entries.Select(entry => entry.Message).ShouldBe(["m4", "m3"]);
        result.Truncated.ShouldBeTrue();
    }

    [Fact]
    public void GivenLineOverMaxLength_WhenTrim_ThenLineCutAndMarkedTruncated()
    {
        // Act
        var result = Trimmer(maxLineLength: 10).Trim([Entry(new string('x', 50))]);

        // Assert
        result.Entries.ShouldHaveSingleItem().Message.ShouldBe(new string('x', 10));
        result.Truncated.ShouldBeTrue();
    }

    [Fact]
    public void GivenTotalOverMaxBytes_WhenTrim_ThenStaysWithinLimitAndMarkedTruncated()
    {
        // Arrange: each message has 10 characters but 20 bytes in UTF-8
        var entries = Enumerable.Range(0, 5).Select(i => Entry(new string('ż', 10), secondsAfter: i)).ToArray();

        // Act
        var result = Trimmer(maxBytes: 50).Trim(entries);

        // Assert
        result.Entries.Count.ShouldBe(2);
        result.Entries.Sum(entry => Encoding.UTF8.GetByteCount(entry.Message)).ShouldBeLessThanOrEqualTo(50);
        result.Truncated.ShouldBeTrue();
    }

    [Fact]
    public void GivenEntriesWithinLimits_WhenTrim_ThenAllKeptNewestFirstAndNotTruncated()
    {
        // Act
        var result = Trimmer().Trim([Entry("old"), Entry("new", secondsAfter: 1)]);

        // Assert
        result.Entries.Select(entry => entry.Message).ShouldBe(["new", "old"]);
        result.Truncated.ShouldBeFalse();
    }

    [Fact]
    public void GivenNoEntries_WhenTrim_ThenEmptyAndNotTruncated()
    {
        // Act
        var result = Trimmer().Trim([]);

        // Assert
        result.Entries.ShouldBeEmpty();
        result.Truncated.ShouldBeFalse();
    }

    #region Arrange

    private static LogEntryDto Entry(string message, int secondsAfter = 0) =>
        new(new DateTimeOffset(2026, 12, 12, 10, 0, secondsAfter, TimeSpan.Zero), "Error", message);

    private static LogTrimmer Trimmer(int maxLines = 200, int maxLineLength = 2_000, int maxBytes = 32_768) =>
        new(Options.Create(new LogOptions { MaxLines = maxLines, MaxLineLength = maxLineLength, MaxBytes = maxBytes }));

    #endregion
}
