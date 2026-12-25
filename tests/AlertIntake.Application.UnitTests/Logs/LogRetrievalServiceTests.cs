using AlertIntake.Application.Common;
using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Enums;
using AlertIntake.Application.Logs.Services;
using AlertIntake.Application.Logs.Services.Implementations;
using FluentValidation;
using FluentValidation.Results;
using NSubstitute;
using OneOf;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Logs;

public sealed class LogRetrievalServiceTests
{
    [Fact]
    public async Task GivenLogs_WhenGet_ThenReturnsRedactedUntruncatedLogs()
    {
        // Arrange
        SetupLogSourceToReturn(new LogBatchDto([new LogEntryDto(_alertTime, "Error", "password=hunter2 failed")]));

        // Act
        var result = await _logRetrievalService.GetAsync(_request, CancellationToken.None);

        // Assert
        result.AsT0.Entries.ShouldHaveSingleItem().Message.ShouldBe("password=[REDACTED:secret] failed");
        result.AsT0.Truncated.ShouldBeFalse();
    }

    [Fact]
    public async Task GivenRequest_WhenGet_ThenQueriesServiceAndEnvironmentWithConfiguredWindowLevelAndOneLineOverLimit()
    {
        // Arrange
        SetupLogSourceToReturn(new LogBatchDto([]));

        // Act
        await _logRetrievalService.GetAsync(_request, CancellationToken.None);

        // Assert
        await _source.Received(1).QueryAsync(
            new LogQueryDto("orders", "staging", _alertTime.AddMinutes(-15), _alertTime.AddMinutes(5), LogSeverity.Warning, 201),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenNoLogs_WhenGet_ThenReturnsEmptyResult()
    {
        // Arrange
        SetupLogSourceToReturn(new LogBatchDto([]));

        // Act
        var result = await _logRetrievalService.GetAsync(_request, CancellationToken.None);

        // Assert
        result.AsT0.Entries.ShouldBeEmpty();
        result.AsT0.Truncated.ShouldBeFalse();
    }

    [Fact]
    public async Task GivenInvalidRequest_WhenGet_ThenInvalidRequestErrorAndSourceNotQueried()
    {
        // Arrange
        _validator.Validate(_request).Returns(new ValidationResult([new ValidationFailure("Service", "Service is required.")]));

        // Act
        var result = await _logRetrievalService.GetAsync(_request, CancellationToken.None);

        // Assert
        result.AsT1.Code.ShouldBe(LogErrors.InvalidRequestCode);
        result.AsT1.Details["Service"].ShouldBe(["Service is required."]);
        await _source.DidNotReceive().QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenSourceError_WhenGet_ThenReturnsErrorAfterSingleQuery()
    {
        // Arrange
        var error = new ErrorDto(LogErrors.SourceUnavailableCode, "Seq is unreachable.", new Dictionary<string, string[]>(StringComparer.Ordinal));
        SetupLogSourceToReturn(error);

        // Act
        var result = await _logRetrievalService.GetAsync(_request, CancellationToken.None);

        // Assert
        result.AsT1.ShouldBe(error);
        await _source.Received(1).QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>());
    }

    #region Arrange

    private readonly DateTimeOffset _alertTime = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private readonly ILogSource _source = Substitute.For<ILogSource>();
    private readonly IValidator<GetLogsDto> _validator = Substitute.For<IValidator<GetLogsDto>>();
    private readonly ILogLimitsConfigurationProvider _logLimitsConfigurationProvider = Substitute.For<ILogLimitsConfigurationProvider>();
    private readonly GetLogsDto _request;
    private readonly LogRetrievalService _logRetrievalService;

    public LogRetrievalServiceTests()
    {
        _request = new GetLogsDto("orders", "staging", _alertTime);
        _validator.Validate(Arg.Any<GetLogsDto>()).Returns(new ValidationResult());
        _logLimitsConfigurationProvider.GetWindowBefore().Returns(TimeSpan.FromMinutes(15));
        _logLimitsConfigurationProvider.GetWindowAfter().Returns(TimeSpan.FromMinutes(5));
        _logLimitsConfigurationProvider.GetMinimumLevel().Returns(LogSeverity.Warning);
        _logLimitsConfigurationProvider.GetMaxLines().Returns(200);
        _logLimitsConfigurationProvider.GetMaxLineLength().Returns(2_000);
        _logLimitsConfigurationProvider.GetMaxBytes().Returns(32_768);
        _logRetrievalService = new LogRetrievalService(
            _source,
            _validator,
            new LogRedactor(),
            new LogTrimmer(_logLimitsConfigurationProvider),
            _logLimitsConfigurationProvider);
    }

    private void SetupLogSourceToReturn(OneOf<LogBatchDto, ErrorDto> outcome)
        => _source.QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>()).Returns(outcome);

    #endregion
}
