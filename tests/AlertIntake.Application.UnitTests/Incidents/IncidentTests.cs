using AlertIntake.Application.Incidents;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Incidents;

public sealed class IncidentTests
{
    [Fact]
    public void GivenValidData_WhenCreate_ThenIncidentIsOpen()
    {
        // Act
        var incident = CreateIncident();

        // Assert
        incident.Status.ShouldBe(IncidentStatus.Open);
    }

    [Fact]
    public void GivenValidData_WhenCreate_ThenCopiesAlertFieldsAndCreatedAt()
    {
        // Act
        var incident = CreateIncident();

        // Assert
        incident.Fingerprint.ShouldBe(Fingerprint);
        incident.Labels.ShouldBe(Labels);
        incident.Annotations.ShouldBe(Annotations);
        incident.StartsAt.ShouldBe(StartsAt);
        incident.GeneratorUrl.ShouldBe(GeneratorUrl);
        incident.CreatedAt.ShouldBe(CreatedAt);
    }

    [Fact]
    public void GivenTwoCreations_WhenCreate_ThenEachIncidentHasUniqueNonEmptyId()
    {
        // Act
        var first = CreateIncident();
        var second = CreateIncident();

        // Assert
        first.Id.ShouldNotBe(Guid.Empty);
        first.Id.ShouldNotBe(second.Id);
    }

    [Fact]
    public void GivenOpenIncident_WhenWithEvidence_ThenReturnsCopyWithOnlyEvidenceAddedAndKeepsOriginalUnchanged()
    {
        // Arrange
        var incident = CreateIncident();
        var evidence = LogEvidence.NoLogsFound(CreatedAt);

        // Act
        var updated = incident.WithEvidence(evidence);

        // Assert
        updated.ShouldNotBeSameAs(incident);
        updated.Id.ShouldBe(incident.Id);
        updated.Fingerprint.ShouldBe(incident.Fingerprint);
        updated.Status.ShouldBe(IncidentStatus.Open);
        updated.Evidence.ShouldBe(evidence);
        incident.Evidence.ShouldBeNull();
    }

    [Fact]
    public void GivenOpenIncident_WhenMarkNeedsHuman_ThenReturnsNeedsHumanCopyWithReasonAndSameIdAndKeepsOriginalUnchanged()
    {
        // Arrange
        var incident = CreateIncident();

        // Act
        var updated = incident.MarkNeedsHuman("Log source unavailable.");

        // Assert
        updated.Status.ShouldBe(IncidentStatus.NeedsHuman);
        updated.NeedsHumanReason.ShouldBe("Log source unavailable.");
        updated.Id.ShouldBe(incident.Id);
        incident.Status.ShouldBe(IncidentStatus.Open);
    }

    [Fact]
    public void GivenDiagnosedText_WhenMarkDiagnosed_ThenStatusDiagnosedWithText()
    {
        // Arrange
        var incident = CreateIncident().WithDiagnosis("Database pool exhausted.");

        // Act
        var updated = incident.MarkDiagnosed();

        // Assert
        updated.Status.ShouldBe(IncidentStatus.Diagnosed);
        updated.Diagnosis.ShouldBe("Database pool exhausted.");
    }

    [Fact]
    public void GivenDiagnosedText_WhenMarkNeedsSourceCode_ThenStatusNeedsSourceCodeWithText()
    {
        // Arrange
        var incident = CreateIncident().WithDiagnosis("Null reference in order handler.");

        // Act
        var updated = incident.MarkNeedsSourceCode();

        // Assert
        updated.Status.ShouldBe(IncidentStatus.NeedsSourceCode);
        updated.Diagnosis.ShouldBe("Null reference in order handler.");
    }

    [Fact]
    public void GivenDiagnosedText_WhenMarkNeedsHuman_ThenReturnsNeedsHumanStatusAndKeepsDiagnosis()
    {
        // Arrange
        var incident = CreateIncident().WithDiagnosis("Cause is unclear.");

        // Act
        var updated = incident.MarkNeedsHuman("The model could not determine the cause.");

        // Assert
        updated.Status.ShouldBe(IncidentStatus.NeedsHuman);
        updated.Diagnosis.ShouldBe("Cause is unclear.");
    }

    [Fact]
    public void GivenNeedsSourceCodeIncident_WhenMarkNeedsFix_ThenReturnsNeedsFixStatusWithCodeAnalysisAndKeepsDiagnosis()
    {
        // Arrange
        var incident = CreateIncident().WithDiagnosis("cause").MarkNeedsSourceCode();
        var codeAnalysis = new CodeAnalysisResult("Null order", [new CodeLocation("src/Orders.cs", 10, 12)]);

        // Act
        var updated = incident.MarkNeedsFix(codeAnalysis);

        // Assert
        updated.Status.ShouldBe(IncidentStatus.NeedsFix);
        updated.CodeAnalysis.ShouldBe(codeAnalysis);
        updated.Diagnosis.ShouldBe("cause");
    }

    #region Arrange

    private const string Fingerprint = "abc123";
    private const string GeneratorUrl = "http://prometheus/graph";
    private static readonly DateTimeOffset StartsAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
    private static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.Ordinal) { ["alertname"] = "High5xx" };
    private static readonly IReadOnlyDictionary<string, string> Annotations = new Dictionary<string, string>(StringComparer.Ordinal) { ["summary"] = "5xx rate high" };

    private static Incident CreateIncident()
        => Incident.Create(Fingerprint, Labels, Annotations, StartsAt, GeneratorUrl, CreatedAt);

    #endregion
}
