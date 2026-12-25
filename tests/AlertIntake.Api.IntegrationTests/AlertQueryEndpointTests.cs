using System.Net;
using System.Net.Http.Json;
using AlertIntake.Api.Incidents.DTOs;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Incidents.Enums;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace AlertIntake.Api.IntegrationTests;

public sealed class AlertQueryEndpointTests(AlertIntakeApiFactory factory)
    : IClassFixture<AlertIntakeApiFactory>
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
        var alert = await GetProcessedAsync(incident.Id);

        // Assert
        alert.Id.ShouldBe(incident.Id);
        alert.Fingerprint.ShouldBe(incident.Fingerprint);
        alert.Status.ShouldBe(nameof(IncidentStatus.Diagnosed));
        alert.Labels.ShouldBe(incident.Labels);
        alert.Annotations.ShouldBe(incident.Annotations);
        alert.StartsAt.ShouldBe(incident.StartsAt);
        alert.GeneratorUrl.ShouldBe(incident.GeneratorUrl);
        alert.CreatedAt.ShouldBe(incident.CreatedAt);
    }

    [Fact]
    public async Task GivenProcessedAlert_WhenGetById_ThenReturnsEvidence()
    {
        // Arrange
        var incident = await SaveAlertAsync("fp-details-evidence");

        // Act
        var alert = await GetProcessedAsync(incident.Id);

        // Assert
        alert.Status.ShouldBe(nameof(IncidentStatus.Diagnosed));
        alert.NeedsHumanReason.ShouldBeNull();
        var evidence = alert.Evidence.ShouldNotBeNull();
        evidence.Status.ShouldBe(nameof(EvidenceStatus.Collected));
        evidence.Truncated.ShouldBeFalse();
        evidence.Entries.ShouldHaveSingleItem().Message.ShouldBe(AlertIntakeApiFactory.LogMessage);
    }

    [Fact]
    public async Task GivenProcessedAlert_WhenGetById_ThenReturnsDiagnosis()
    {
        // Arrange
        var incident = await SaveAlertAsync("fp-details-diagnosis");

        // Act
        var alert = await GetProcessedAsync(incident.Id);

        // Assert
        alert.Diagnosis.ShouldBe(AlertIntakeApiFactory.DiagnosisCause);
    }

    [Fact]
    public async Task GivenAnalyzedIncident_WhenGetById_ThenReturnsCodeAnalysis()
    {
        // Arrange
        await _client.PostAsJsonAsync("/alerts/alertmanager",
            Payloads.FiringFor(AlertIntakeApiFactory.SourceCodeService, "fp-details-code"));
        var repository = factory.Services.GetRequiredService<IIncidentRepository>();
        var incident = repository.FindOpenByFingerprint("fp-details-code").ShouldNotBeNull();

        // Act
        var alert = await GetProcessedAsync(incident.Id);

        // Assert
        var codeAnalysis = alert.CodeAnalysis.ShouldNotBeNull();
        codeAnalysis.Description.ShouldBe(AlertIntakeApiFactory.CodeDescription);
        codeAnalysis.Locations.ShouldBe([new CodeLocationResponseDto(AlertIntakeApiFactory.CodeFile, 1, 1)]);
    }

    [Fact]
    public async Task GivenLogSourceFailure_WhenGetById_ThenReturnsNeedsHumanReason()
    {
        // Arrange
        await _client.PostAsJsonAsync("/alerts/alertmanager",
            Payloads.FiringFor(AlertIntakeApiFactory.UnavailableService, "fp-details-failure"));
        var repository = factory.Services.GetRequiredService<IIncidentRepository>();
        var incident = repository.FindOpenByFingerprint("fp-details-failure").ShouldNotBeNull();

        // Act
        var alert = await GetProcessedAsync(incident.Id);

        // Assert
        alert.Status.ShouldBe(nameof(IncidentStatus.NeedsHuman));
        alert.NeedsHumanReason.ShouldBe(AlertIntakeApiFactory.UnavailableMessage);
        alert.Evidence.ShouldBeNull();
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

    private async Task<IncidentDetailsResponseDto> GetProcessedAsync(Guid id)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            var alert = (await _client.GetFromJsonAsync<IncidentDetailsResponseDto>($"/alerts/{id}", timeout.Token)
                .ConfigureAwait(false)).ShouldNotBeNull();
            if (alert.Status is not (nameof(IncidentStatus.Open) or nameof(IncidentStatus.NeedsSourceCode)))
            {
                return alert;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50), timeout.Token).ConfigureAwait(false);
        }
    }

    private sealed record ProblemBody(string Code);

    #endregion
}
