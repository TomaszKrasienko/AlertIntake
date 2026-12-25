using AlertIntake.AnalysisWorkflow.Diagnoses.Services;
using AlertIntake.AnalysisWorkflow.Diagnoses.Services.Implementations;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Logs.Services.Implementations;
using NSubstitute;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.Diagnoses;

public sealed class DiagnosisPromptFactoryTests
{
    [Fact]
    public void GivenLabelsAndAnnotations_WhenCreate_ThenPromptContainsSortedKeyValueLines()
    {
        // Arrange
        var incident = CreateIncident(
            labels: Values("service", "orders"),
            annotations: Values("summary", "5xx rate high"));

        // Act
        var prompt = _diagnosisPromptFactory.Create(incident);

        // Assert
        prompt.Input.ShouldContain("<alert>\nservice=orders\nsummary=5xx rate high\n</alert>");
    }

    [Fact]
    public void GivenSecretInAnnotation_WhenCreate_ThenPromptContainsRedactionMarkerInsteadOfSecret()
    {
        // Arrange
        var incident = CreateIncident(annotations: Values("description", "login failed password=hunter2"));

        // Act
        var prompt = _diagnosisPromptFactory.Create(incident);

        // Assert
        prompt.Input.ShouldContain("description=login failed password=[REDACTED:secret]");
        prompt.Input.ShouldNotContain("hunter2");
    }

    [Fact]
    public void GivenSecretNamedLabel_WhenCreate_ThenValueRedacted()
    {
        // Arrange
        var incident = CreateIncident(labels: Values("db_password", "hunter2"));

        // Act
        var prompt = _diagnosisPromptFactory.Create(incident);

        // Assert
        prompt.Input.ShouldContain("db_password=[REDACTED:secret]");
        prompt.Input.ShouldNotContain("hunter2");
    }

    [Fact]
    public void GivenCollectedLogs_WhenCreate_ThenPromptContainsLogLines()
    {
        // Arrange
        var entry = new EvidenceEntry(StartsAt, "Error", "Database timeout");
        var incident = CreateIncident().WithEvidence(LogEvidence.Collected([entry], truncated: false, StartsAt));

        // Act
        var prompt = _diagnosisPromptFactory.Create(incident);

        // Assert
        prompt.Input.ShouldContain("<logs>\n2026-12-01T10:00:00.0000000+00:00 Error Database timeout\n</logs>");
    }

    [Fact]
    public void GivenHugeAnnotation_WhenCreate_ThenAlertSectionIsCut()
    {
        // Arrange
        var incident = CreateIncident(annotations: Values("description", new string('x', 10_000)));

        // Act
        var prompt = _diagnosisPromptFactory.Create(incident);

        // Assert
        var alertSection = prompt.Input.Split("<alert>\n")[1].Split("\n</alert>")[0];
        alertSection.Length.ShouldBe(4000);
    }

    [Fact]
    public void GivenGeneratorUrl_WhenCreate_ThenPromptDoesNotContainIt()
    {
        // Arrange
        var incident = CreateIncident();

        // Act
        var prompt = _diagnosisPromptFactory.Create(incident);

        // Assert
        prompt.Input.ShouldNotContain(GeneratorUrl);
    }

    #region Arrange

    private const string Instructions = "diagnose this";

    private const string GeneratorUrl = "http://prometheus/graph";
    private static readonly DateTimeOffset StartsAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private readonly DiagnosisPromptFactory _diagnosisPromptFactory = new(new LogRedactor(), CreateInstructionsProvider());

    private static IDiagnosisInstructionsProvider CreateInstructionsProvider()
    {
        var provider = Substitute.For<IDiagnosisInstructionsProvider>();
        provider.Get().Returns(Instructions);
        return provider;
    }

    private static Dictionary<string, string> Values(string name, string value)
        => new(StringComparer.Ordinal) { [name] = value };

    private static Incident CreateIncident(
        Dictionary<string, string>? labels = null,
        Dictionary<string, string>? annotations = null) =>
        Incident.Create(
            "fp",
            labels ?? Values("alertname", "High5xx"),
            annotations ?? Values("summary", "5xx rate high"),
            StartsAt,
            GeneratorUrl,
            StartsAt);

    #endregion
}
