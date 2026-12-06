using System.Net;
using AlertIntake.Ui.Testing;
using AlertIntake.Ui.Testing.DTOs;
using AlertIntake.Ui.Testing.Services.Implementations;
using Shouldly;

namespace AlertIntake.Ui.UnitTests.Testing;

public sealed class TestAlertSenderTests
{
    [Fact]
    public async Task GivenWebhook_WhenSend_ThenPostsToAlertmanagerEndpoint()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.Accepted);
        var sender = CreateSender(handler);

        // Act
        await sender.SendAsync(_webhook, CancellationToken.None);

        // Assert
        handler.LastRequest.ShouldNotBeNull();
        handler.LastRequest.Method.ShouldBe(HttpMethod.Post);
        handler.LastRequest.RequestUri.ShouldBe(new Uri("http://api.test/alerts/alertmanager"));
        handler.LastRequestBody.ShouldNotBeNull();
        handler.LastRequestBody.ShouldContain("\"generatorURL\":\"http://prometheus/graph\"");
        handler.LastRequestBody.ShouldContain("\"fingerprint\":\"abc123\"");
    }

    [Fact]
    public async Task GivenApiAccepts_WhenSend_ThenReturnsResultWithStatusCode()
    {
        // Arrange
        var sender = CreateSender(new StubHttpMessageHandler(HttpStatusCode.Accepted));

        // Act
        var outcome = await sender.SendAsync(_webhook, CancellationToken.None);

        // Assert
        outcome.IsT0.ShouldBeTrue();
        outcome.AsT0.StatusCode.ShouldBe(202);
    }

    [Fact]
    public async Task GivenApiReturnsProblemDetails_WhenSend_ThenReturnsErrorWithCodeAndDetails()
    {
        // Arrange
        const string problem = """
            {"title":"One or more validation errors occurred.","detail":"Alert batch is invalid.","status":400,"code":"alerts.invalid_batch",
             "errors":{"Alerts[0].Fingerprint":["Fingerprint is required."]}}
            """;
        var sender = CreateSender(new StubHttpMessageHandler(HttpStatusCode.BadRequest, problem));

        // Act
        var outcome = await sender.SendAsync(_webhook, CancellationToken.None);

        // Assert
        outcome.IsT1.ShouldBeTrue();
        outcome.AsT1.Code.ShouldBe("alerts.invalid_batch");
        outcome.AsT1.Message.ShouldBe("Alert batch is invalid.");
        outcome.AsT1.Details["Alerts[0].Fingerprint"].ShouldBe(["Fingerprint is required."]);
    }

    [Fact]
    public async Task GivenApiReturnsErrorWithoutProblemDetails_WhenSend_ThenReturnsUnexpectedStatusError()
    {
        // Arrange
        var sender = CreateSender(new StubHttpMessageHandler(HttpStatusCode.InternalServerError, "oops"));

        // Act
        var outcome = await sender.SendAsync(_webhook, CancellationToken.None);

        // Assert
        outcome.IsT1.ShouldBeTrue();
        outcome.AsT1.Code.ShouldBe(TestingErrors.UnexpectedStatusCode);
        outcome.AsT1.Message.ShouldContain("500");
    }

    [Fact]
    public async Task GivenApiUnreachable_WhenSend_ThenReturnsApiUnreachableError()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, exception: new HttpRequestException("Connection refused"));
        var sender = CreateSender(handler);

        // Act
        var outcome = await sender.SendAsync(_webhook, CancellationToken.None);

        // Assert
        outcome.IsT1.ShouldBeTrue();
        outcome.AsT1.Code.ShouldBe(TestingErrors.ApiUnreachableCode);
    }

    #region Arrange

    private readonly AlertmanagerWebhookRequestDto _webhook = new(
        "4",
        "{}:{alertname=\"High5xx\"}",
        "firing",
        "alert-intake",
        [
            new AlertmanagerAlertDto(
                "firing",
                "abc123",
                new Dictionary<string, string>(StringComparer.Ordinal) { ["alertname"] = "High5xx" },
                new Dictionary<string, string>(StringComparer.Ordinal) { ["summary"] = "5xx rate above threshold" },
                new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
                "http://prometheus/graph"),
        ]);

    private static TestAlertSender CreateSender(StubHttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("http://api.test/") });

    #endregion
}
