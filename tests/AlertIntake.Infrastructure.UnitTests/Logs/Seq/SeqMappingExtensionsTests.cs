using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Enums;
using AlertIntake.Infrastructure.Logs.Seq;
using AlertIntake.Infrastructure.Logs.Seq.DTOs;
using AlertIntake.Infrastructure.Logs.Seq.Mappers;
using Shouldly;

namespace AlertIntake.Infrastructure.UnitTests.Logs.Seq;

public sealed class SeqMappingExtensionsTests
{
    [Fact]
    public void GivenQuery_WhenToSeqFilter_ThenFiltersByServiceEnvironmentAndLevels()
    {
        // Act
        var filter = _query.ToSeqFilter(new SeqOptions { BaseUrl = "http://seq.test/" });

        // Assert
        filter.ShouldBe("service = 'orders' and environment = 'staging' and @Level in ['Warning', 'Error', 'Fatal', 'Critical']");
    }

    [Fact]
    public void GivenNoEnvironment_WhenToSeqFilter_ThenFilterHasNoEnvironment()
    {
        // Arrange
        var query = _query with { Environment = null };

        // Act
        var filter = query.ToSeqFilter(new SeqOptions { BaseUrl = "http://seq.test/" });

        // Assert
        filter.ShouldBe("service = 'orders' and @Level in ['Warning', 'Error', 'Fatal', 'Critical']");
    }

    [Fact]
    public void GivenConfiguredServiceProperty_WhenToSeqFilter_ThenFilterUsesIt()
    {
        // Arrange
        var options = new SeqOptions { BaseUrl = "http://seq.test/", ServiceProperty = "@Resource.service.name" };

        // Act
        var filter = _query.ToSeqFilter(options);

        // Assert
        filter.ShouldStartWith("@Resource.service.name = 'orders' and ");
    }

    [Fact]
    public void GivenEventWithException_WhenToLogEntry_ThenMessageContainsException()
    {
        // Arrange
        var seqEvent = new SeqEventDto(_at, "Error", "Order 42 failed", "System.TimeoutException: db");

        // Act
        var entry = seqEvent.ToLogEntry();

        // Assert
        entry.ShouldBe(new LogEntryDto(_at, "Error", "Order 42 failed\nSystem.TimeoutException: db"));
    }

    [Fact]
    public void GivenEventWithoutOptionalFields_WhenToLogEntry_ThenUsesSafeDefaults()
    {
        // Arrange
        var seqEvent = new SeqEventDto(_at, Level: null, RenderedMessage: null, Exception: null);

        // Act
        var entry = seqEvent.ToLogEntry();

        // Assert
        entry.ShouldBe(new LogEntryDto(_at, "Information", string.Empty));
    }

    #region Arrange

    private readonly DateTimeOffset _at = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private readonly LogQueryDto _query;

    public SeqMappingExtensionsTests()
    {
        _query = new LogQueryDto("orders", "staging", _at.AddMinutes(-15), _at.AddMinutes(5), LogSeverity.Warning, 201);
    }

    #endregion
}
