using System.Net;
using System.Net.Http.Json;
using AlertIntake.Api.Incidents.DTOs;
using AlertIntake.Application.Incidents;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace AlertIntake.Api.IntegrationTests;

public sealed class AlertQueryEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task GivenSavedAlert_WhenGetAlerts_ThenListContainsIt()
    {
        // Arrange
        var incident = await SaveAlertAsync("fp-list");

        // Act
        var response = await _client.GetAsync("/alerts");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var alerts = await response.Content.ReadFromJsonAsync<IncidentResponseDto[]>();
        alerts.ShouldNotBeNull().Select(alert => alert.Id).ShouldContain(incident.Id);
    }

    [Fact]
    public async Task GivenSavedAlert_WhenGetById_ThenReturnsAllData()
    {
        // Arrange
        var incident = await SaveAlertAsync("fp-by-id");

        // Act
        var response = await _client.GetAsync($"/alerts/{incident.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var alert = (await response.Content.ReadFromJsonAsync<IncidentResponseDto>()).ShouldNotBeNull();
        alert.Id.ShouldBe(incident.Id);
        alert.Fingerprint.ShouldBe(incident.Fingerprint);
        alert.Status.ShouldBe("Open");
        alert.Labels.ShouldBe(incident.Labels);
        alert.Annotations.ShouldBe(incident.Annotations);
        alert.StartsAt.ShouldBe(incident.StartsAt);
        alert.GeneratorUrl.ShouldBe(incident.GeneratorUrl);
        alert.CreatedAt.ShouldBe(incident.CreatedAt);
    }

    [Fact]
    public async Task GivenUnknownId_WhenGetById_Then404WithErrorCode()
    {
        // Act
        var response = await _client.GetAsync($"/alerts/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var problem = await response.Content.ReadFromJsonAsync<ProblemBody>();
        problem.ShouldNotBeNull().Code.ShouldBe(IncidentErrors.NotFoundCode);
    }

    #region Arrange

    private readonly HttpClient _client = factory.CreateClient();

    private async Task<Incident> SaveAlertAsync(string fingerprint)
    {
        await _client.PostAsJsonAsync("/alerts/alertmanager", Payloads.Firing(fingerprint)).ConfigureAwait(false);
        var repository = factory.Services.GetRequiredService<IIncidentRepository>();
        return repository.FindOpenByFingerprint(fingerprint).ShouldNotBeNull();
    }

    private sealed record ProblemBody(string Code);

    #endregion
}
