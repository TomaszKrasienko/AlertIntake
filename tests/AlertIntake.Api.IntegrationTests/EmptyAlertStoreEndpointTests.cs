using System.Net;
using System.Net.Http.Json;
using AlertIntake.Api.Incidents.DTOs;
using Shouldly;

namespace AlertIntake.Api.IntegrationTests;

/// <summary>Separate class, so its factory has an empty alert store.</summary>
public sealed class EmptyAlertStoreEndpointTests(AlertIntakeApiFactory factory)
    : IClassFixture<AlertIntakeApiFactory>
{
    [Fact]
    public async Task GivenNothingSaved_WhenGetAlerts_Then200AndEmptyList()
    {
        // Act
        var response = await _client.GetAsync("/alerts");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var alerts = await response.Content.ReadFromJsonAsync<IncidentResponseDto[]>();
        alerts.ShouldNotBeNull().ShouldBeEmpty();
    }

    #region Arrange

    private readonly HttpClient _client = factory.CreateClient();

    #endregion
}
