using System.Net.Http.Json;
using AlertIntake.Application.Incidents;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace AlertIntake.Api.IntegrationTests;

public sealed class CodeAnalysisProcessingTests(AlertIntakeApiFactory factory)
    : IClassFixture<AlertIntakeApiFactory>
{
    [Fact]
    public async Task GivenNeedsSourceCodeDiagnosis_WhenProcessed_ThenIncidentNeedsFixWithCodeAnalysis()
    {
        // Act
        await _client.PostAsJsonAsync("/alerts/alertmanager",
            Payloads.FiringFor(AlertIntakeApiFactory.SourceCodeService, "fp-code"));
        var incident = await WaitForAnalyzedAsync("fp-code");

        // Assert
        incident.Status.ShouldBe(IncidentStatus.NeedsFix);
        var codeAnalysis = incident.CodeAnalysis.ShouldNotBeNull();
        codeAnalysis.Description.ShouldBe(AlertIntakeApiFactory.CodeDescription);
        codeAnalysis.Locations.ShouldBe([new CodeLocation(AlertIntakeApiFactory.CodeFile, 1, 1)]);
    }

    [Fact]
    public async Task GivenFailedCodeAnalysis_WhenNextAlertArrives_ThenItIsProcessed()
    {
        // Arrange
        await _client.PostAsJsonAsync("/alerts/alertmanager",
            Payloads.FiringFor(AlertIntakeApiFactory.FetchFailureService, "fp-code-failure"));
        await WaitForAnalyzedAsync("fp-code-failure");

        // Act
        await _client.PostAsJsonAsync("/alerts/alertmanager",
            Payloads.FiringFor(AlertIntakeApiFactory.SourceCodeService, "fp-code-next"));
        var incident = await WaitForAnalyzedAsync("fp-code-next");

        // Assert
        incident.Status.ShouldBe(IncidentStatus.NeedsFix);
    }

    #region Arrange

    private readonly HttpClient _client = factory.CreateClient();

    private async Task<Incident> WaitForAnalyzedAsync(string fingerprint)
    {
        var repository = factory.Services.GetRequiredService<IIncidentRepository>();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            var incident = repository.FindOpenByFingerprint(fingerprint).ShouldNotBeNull();
            if (incident.Status is not (IncidentStatus.Open or IncidentStatus.NeedsSourceCode))
            {
                return incident;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(50), timeout.Token).ConfigureAwait(false);
        }
    }

    #endregion
}
