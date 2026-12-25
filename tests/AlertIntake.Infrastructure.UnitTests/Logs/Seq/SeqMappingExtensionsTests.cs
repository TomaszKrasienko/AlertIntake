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
        // Arrange
        var query = CreateLogQuery(service: "orders", environment: "staging");

        // Act
        var filter = query.ToSeqFilter(new SeqOptions { BaseUrl = SeqBaseUrl });

        // Assert
        filter.ShouldBe("service = 'orders' and environment = 'staging' and @Level in ['Warning', 'Error', 'Fatal', 'Critical']");
    }

    [Fact]
    public void GivenNoEnvironment_WhenToSeqFilter_ThenReturnsFilterByServiceAndLevelsWithoutEnvironment()
    {
        // Arrange
        var query = CreateLogQuery(service: "orders", environment: null);

        // Act
        var filter = query.ToSeqFilter(new SeqOptions { BaseUrl = SeqBaseUrl });

        // Assert
        filter.ShouldBe("service = 'orders' and @Level in ['Warning', 'Error', 'Fatal', 'Critical']");
    }

    [Fact]
    public void GivenConfiguredServiceProperty_WhenToSeqFilter_ThenFilterUsesIt()
    {
        // Arrange
        var options = new SeqOptions { BaseUrl = SeqBaseUrl, ServiceProperty = "@Resource.service.name" };
        var query = CreateLogQuery(service: "orders", environment: "staging");

        // Act
        var filter = query.ToSeqFilter(options);

        // Assert
        filter.ShouldStartWith("@Resource.service.name = 'orders' and ");
    }

    [Fact]
    public void GivenEventWithException_WhenToLogEntry_ThenReturnsEntryWithExceptionAppendedToMessage()
    {
        // Arrange
        var seqEvent = new SeqEventDto(_eventTime, "Error", "Order 42 failed", "System.TimeoutException: db");

        // Act
        var entry = seqEvent.ToLogEntry();

        // Assert
        entry.ShouldBe(new LogEntryDto(_eventTime, "Error", "Order 42 failed\nSystem.TimeoutException: db"));
    }

    [Fact]
    public void GivenEventWithoutOptionalFields_WhenToLogEntry_ThenUsesSafeDefaults()
    {
        // Arrange
        var seqEvent = new SeqEventDto(_eventTime, Level: null, RenderedMessage: null, Exception: null);

        // Act
        var entry = seqEvent.ToLogEntry();

        // Assert
        entry.ShouldBe(new LogEntryDto(_eventTime, "Information", string.Empty));
    }

    #region Arrange

    private const string SeqBaseUrl = "http://seq.test/";

    private readonly DateTimeOffset _eventTime = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private LogQueryDto CreateLogQuery(string service, string? environment)
        => new(service, environment, _eventTime.AddMinutes(-15), _eventTime.AddMinutes(5), LogSeverity.Warning, 201);

    #endregion
}
