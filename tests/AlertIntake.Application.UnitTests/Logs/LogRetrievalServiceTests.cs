using AlertIntake.Application.Common;
using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Enums;
using AlertIntake.Application.Logs.Services;
using AlertIntake.Application.Logs.Services.Implementations;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Options;
using NSubstitute;
using OneOf;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Logs;

public sealed class LogRetrievalServiceTests
{
    [Fact]
    public async Task GivenLogs_WhenGet_ThenReturnsRedactedLogs()
    {
        // Arrange
        SourceReturns(new LogBatchDto([new LogEntryDto(_at, "Error", "password=hunter2 failed")]));

        // Act
        var result = await _sut.GetAsync(_request, CancellationToken.None);

        // Assert
        result.AsT0.Entries.ShouldHaveSingleItem().Message.ShouldBe("password=[REDACTED:secret] failed");
        result.AsT0.Truncated.ShouldBeFalse();
    }

    [Fact]
    public async Task GivenRequest_WhenGet_ThenQueriesWindowAroundMomentAndOneLineOverLimit()
    {
        // Arrange
        SourceReturns(new LogBatchDto([]));

        // Act
        await _sut.GetAsync(_request, CancellationToken.None);

        // Assert
        await _source.Received(1).QueryAsync(
            new LogQueryDto("orders", "staging", _at.AddMinutes(-15), _at.AddMinutes(5), LogSeverity.Warning, 201),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GivenNoLogs_WhenGet_ThenReturnsEmptyResult()
    {
        // Arrange
        SourceReturns(new LogBatchDto([]));

        // Act
        var result = await _sut.GetAsync(_request, CancellationToken.None);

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
        var result = await _sut.GetAsync(_request, CancellationToken.None);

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
        SourceReturns(error);

        // Act
        var result = await _sut.GetAsync(_request, CancellationToken.None);

        // Assert
        result.AsT1.ShouldBe(error);
        await _source.Received(1).QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>());
    }

    #region Arrange

    private readonly DateTimeOffset _at = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private readonly ILogSource _source = Substitute.For<ILogSource>();
    private readonly IValidator<GetLogsDto> _validator = Substitute.For<IValidator<GetLogsDto>>();
    private readonly GetLogsDto _request;
    private readonly LogRetrievalService _sut;

    public LogRetrievalServiceTests()
    {
        _request = new GetLogsDto("orders", "staging", _at);
        _validator.Validate(Arg.Any<GetLogsDto>()).Returns(new ValidationResult());
        var options = Options.Create(new LogOptions());
        _sut = new LogRetrievalService(_source, _validator, new LogRedactor(), new LogTrimmer(options), options);
    }

    private void SourceReturns(OneOf<LogBatchDto, ErrorDto> outcome) =>
        _source.QueryAsync(Arg.Any<LogQueryDto>(), Arg.Any<CancellationToken>()).Returns(outcome);

    #endregion
}
