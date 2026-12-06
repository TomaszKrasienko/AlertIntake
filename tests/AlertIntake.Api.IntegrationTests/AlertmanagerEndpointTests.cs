using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AlertIntake.Application.Alerts;
using AlertIntake.Application.Incidents;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace AlertIntake.Api.IntegrationTests;

public sealed class AlertmanagerEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task GivenFiringAlerts_WhenPostAlerts_Then202AndIncidentsStored()
    {
        // Arrange
        var payload = Payloads.Firing("fp-202-a", "fp-202-b");

        // Act
        var response = await _client.PostAsJsonAsync(Route, payload);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        Repository.FindOpenByFingerprint("fp-202-a").ShouldNotBeNull();
        Repository.FindOpenByFingerprint("fp-202-b").ShouldNotBeNull();
    }

    [Fact]
    public async Task GivenSameAlertSentTwice_WhenPostAlerts_ThenOneIncident()
    {
        // Arrange
        var payload = Payloads.Firing("fp-dup");
        await _client.PostAsJsonAsync(Route, payload);

        // Act
        var response = await _client.PostAsJsonAsync(Route, payload);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        Repository.GetAll().Count(i => i.Fingerprint == "fp-dup").ShouldBe(1);
    }

    [Fact]
    public async Task GivenResolvedAlert_WhenPostAlerts_Then202AndNothingStored()
    {
        // Arrange
        var payload = Payloads.Resolved("fp-resolved");

        // Act
        var response = await _client.PostAsJsonAsync(Route, payload);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        Repository.FindOpenByFingerprint("fp-resolved").ShouldBeNull();
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("""{"version":"4","status":"firing","alerts":[]}""")]
    [InlineData("""{"version":"4","status":"firing","alerts":[{"status":"weird","fingerprint":"x","labels":{},"annotations":{},"startsAt":"2026-12-01T10:00:00Z"}]}""")]
    [InlineData("""{"version":"4","status":"firing","alerts":[{"status":"firing","fingerprint":"","labels":{},"annotations":{},"startsAt":"2026-12-01T10:00:00Z"}]}""")]
    public async Task GivenMalformedPayload_WhenPostAlerts_Then400AndNothingStored(string body)
    {
        // Arrange
        var countBefore = Repository.GetAll().Count;
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        // Act
        var response = await _client.PostAsync(Route, content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        Repository.GetAll().Count.ShouldBe(countBefore);
    }

    [Fact]
    public async Task GivenAlertWithEmptyFingerprint_WhenPostAlerts_Then400WithErrorCode()
    {
        // Arrange
        var payload = Payloads.Firing("");

        // Act
        var response = await _client.PostAsJsonAsync(Route, payload);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("code").GetString().ShouldBe(AlertErrors.InvalidBatchCode);
    }

    #region Arrange

    private const string Route = "/alerts/alertmanager";
    private readonly HttpClient _client = factory.CreateClient();
    private IIncidentRepository Repository => factory.Services.GetRequiredService<IIncidentRepository>();

    #endregion
}
