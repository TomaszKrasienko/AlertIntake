using System.Net;
using System.Net.Http.Json;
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
        Repository.GetAll().Count(i => string.Equals(i.Fingerprint, "fp-dup", StringComparison.Ordinal)).ShouldBe(1);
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
