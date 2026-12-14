using System.Net.Http.Json;
using AlertIntake.Application.Incidents;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace AlertIntake.Api.IntegrationTests;

public sealed class EvidenceProcessingTests(AlertIntakeApiFactory factory)
    : IClassFixture<AlertIntakeApiFactory>
{
    [Fact]
    public async Task GivenNewAlertWithService_WhenProcessed_ThenIncidentHasEvidence()
    {
        // Act
        await _client.PostAsJsonAsync("/alerts/alertmanager", Payloads.Firing("fp-evidence"));
        var evidence = await WaitForEvidenceAsync("fp-evidence");

        // Assert
        evidence.ShouldNotBeNull().Entries.ShouldHaveSingleItem().Message.ShouldBe(AlertIntakeApiFactory.LogMessage);
    }

    #region Arrange

    private readonly HttpClient _client = factory.CreateClient();

    // the analysis runs in the background, after the alert is acknowledged
    private async Task<LogEvidence?> WaitForEvidenceAsync(string fingerprint)
    {
        var repository = factory.Services.GetRequiredService<IIncidentRepository>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!timeout.IsCancellationRequested)
        {
            var evidence = repository.FindOpenByFingerprint(fingerprint)?.Evidence;
            if (evidence is not null)
            {
                return evidence;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50)).ConfigureAwait(false);
        }

        return null;
    }

    #endregion
}
