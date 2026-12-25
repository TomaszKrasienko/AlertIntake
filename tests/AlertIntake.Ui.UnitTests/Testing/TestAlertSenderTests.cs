using System.Net;
using System.Text.Json;
using AlertIntake.Ui.Testing;
using AlertIntake.Ui.Testing.DTOs;
using AlertIntake.Ui.Testing.Services.Implementations;
using Shouldly;

namespace AlertIntake.Ui.UnitTests.Testing;

public sealed class TestAlertSenderTests
{
    [Fact]
    public async Task GivenWebhook_WhenSend_ThenPostsWebhookToAlertmanagerEndpoint()
    {
        // Arrange
        var handler = new StubHttpMessageHandler(HttpStatusCode.Accepted);
        var sender = CreateSender(handler);

        // Act
        await sender.SendAsync(_webhook, CancellationToken.None);

        // Assert
        handler.LastRequest.ShouldNotBeNull();
        handler.LastRequest.Method.ShouldBe(HttpMethod.Post);
        handler.LastRequest.RequestUri.ShouldBe(new Uri(BaseAddress, "alerts/alertmanager"));
        handler.LastRequestBody.ShouldNotBeNull();
        var sent = JsonSerializer.Deserialize<AlertmanagerWebhookRequestDto>(handler.LastRequestBody, JsonSerializerOptions.Web);
        sent.ShouldNotBeNull();
        sent.Version.ShouldBe(_webhook.Version);
        sent.GroupKey.ShouldBe(_webhook.GroupKey);
        sent.Status.ShouldBe(_webhook.Status);
        sent.Receiver.ShouldBe(_webhook.Receiver);
        var sentAlert = sent.Alerts.ShouldHaveSingleItem();
        var expectedAlert = _webhook.Alerts[0];
        sentAlert.Status.ShouldBe(expectedAlert.Status);
        sentAlert.Fingerprint.ShouldBe(expectedAlert.Fingerprint);
        sentAlert.Labels.ShouldBe(expectedAlert.Labels, ignoreOrder: true);
        sentAlert.Annotations.ShouldBe(expectedAlert.Annotations, ignoreOrder: true);
        sentAlert.StartsAt.ShouldBe(expectedAlert.StartsAt);
        sentAlert.GeneratorUrl.ShouldBe(expectedAlert.GeneratorUrl);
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
        outcome.AsT0.StatusCode.ShouldBe((int)HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task GivenApiReturnsProblemDetails_WhenSend_ThenReturnsErrorWithCodeMessageAndDetails()
    {
        // Arrange
        var problem = new ProblemResponse(
            "One or more validation errors occurred.",
            "Alert batch is invalid.",
            (int)HttpStatusCode.BadRequest,
            "alerts.invalid_batch",
            new Dictionary<string, string[]>(StringComparer.Ordinal) { ["Alerts[0].Fingerprint"] = ["Fingerprint is required."] });
        var sender = CreateSender(new StubHttpMessageHandler(HttpStatusCode.BadRequest, Serialize(problem)));

        // Act
        var outcome = await sender.SendAsync(_webhook, CancellationToken.None);

        // Assert
        outcome.IsT1.ShouldBeTrue();
        outcome.AsT1.Code.ShouldBe(problem.Code);
        outcome.AsT1.Message.ShouldBe(problem.Detail);
        var (field, messages) = outcome.AsT1.Details.ShouldHaveSingleItem();
        field.ShouldBe("Alerts[0].Fingerprint");
        messages.ShouldBe(problem.Errors!["Alerts[0].Fingerprint"]);
    }

    [Fact]
    public async Task GivenProblemDetailsWithoutDetail_WhenSend_ThenReturnsErrorWithTitleAsMessageAndNoDetails()
    {
        // Arrange
        var problem = new ProblemResponse(
            "One or more validation errors occurred.",
            null,
            (int)HttpStatusCode.BadRequest,
            "alerts.invalid_batch",
            null);
        var sender = CreateSender(new StubHttpMessageHandler(HttpStatusCode.BadRequest, Serialize(problem)));

        // Act
        var outcome = await sender.SendAsync(_webhook, CancellationToken.None);

        // Assert
        outcome.IsT1.ShouldBeTrue();
        outcome.AsT1.Message.ShouldBe(problem.Title);
        outcome.AsT1.Details.ShouldBeEmpty();
    }

    [Fact]
    public async Task GivenApiReturnsErrorWithoutProblemDetails_WhenSend_ThenReturnsUnexpectedStatusErrorWithStatusCodeInMessage()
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

    private static readonly Uri BaseAddress = new("http://api.test/");

    private readonly AlertmanagerWebhookRequestDto _webhook = new(
        AlertmanagerWebhook.Version,
        "test-group",
        AlertmanagerWebhook.FiringStatus,
        AlertmanagerWebhook.Receiver,
        [
            new AlertmanagerAlertDto(
                AlertmanagerWebhook.FiringStatus,
                "abc123",
                new Dictionary<string, string>(StringComparer.Ordinal) { ["alertname"] = "High5xx" },
                new Dictionary<string, string>(StringComparer.Ordinal) { ["summary"] = "5xx rate above threshold" },
                new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
                AlertmanagerWebhook.GeneratorUrl),
        ]);

    private static string Serialize(ProblemResponse problem) => JsonSerializer.Serialize(problem, JsonSerializerOptions.Web);

    private static TestAlertSender CreateSender(StubHttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = BaseAddress });

    private sealed record ProblemResponse(
        string Title,
        string? Detail,
        int Status,
        string Code,
        IReadOnlyDictionary<string, string[]>? Errors);

    #endregion
}
