using System.Net.Http.Json;
using AlertIntake.Application.Incidents;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace AlertIntake.Api.IntegrationTests;

public sealed class DiagnosisProcessingTests(AlertIntakeApiFactory factory)
    : IClassFixture<AlertIntakeApiFactory>
{
    [Fact]
    public async Task GivenNewAlert_WhenProcessed_ThenIncidentIsDiagnosed()
    {
        // Act
        await _client.PostAsJsonAsync("/alerts/alertmanager", Payloads.Firing("fp-diagnosis"));
        var incident = await WaitForProcessedAsync("fp-diagnosis");

        // Assert
        incident.Status.ShouldBe(IncidentStatus.Diagnosed);
        incident.Diagnosis.ShouldBe(AlertIntakeApiFactory.DiagnosisCause);
    }

    [Fact]
    public async Task GivenModelFailure_WhenProcessed_ThenNeedsHumanWithReason()
    {
        // Act
        await _client.PostAsJsonAsync("/alerts/alertmanager",
            Payloads.FiringFor(AlertIntakeApiFactory.ModelFailureService, "fp-model-failure"));
        var incident = await WaitForProcessedAsync("fp-model-failure");

        // Assert
        incident.Status.ShouldBe(IncidentStatus.NeedsHuman);
        incident.NeedsHumanReason.ShouldBe(AlertIntakeApiFactory.ModelFailureMessage);
    }

    #region Arrange

    private readonly HttpClient _client = factory.CreateClient();

    private async Task<Incident> WaitForProcessedAsync(string fingerprint)
    {
        var repository = factory.Services.GetRequiredService<IIncidentRepository>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            var incident = repository.FindOpenByFingerprint(fingerprint).ShouldNotBeNull();
            if (incident.Status != IncidentStatus.Open)
            {
                return incident;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50), timeout.Token).ConfigureAwait(false);
        }
    }

    #endregion
}
