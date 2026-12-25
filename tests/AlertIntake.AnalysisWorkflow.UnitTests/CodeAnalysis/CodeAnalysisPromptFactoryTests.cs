using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;
using AlertIntake.Application.Incidents;
using AlertIntake.Application.Logs.Services.Implementations;
using NSubstitute;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.CodeAnalysis;

public sealed class CodeAnalysisPromptFactoryTests
{
    [Fact]
    public void GivenIncident_WhenCreate_ThenContainsRedactedAlertDiagnosisAndLogs()
    {
        // Arrange
        var labels = new Dictionary<string, string>(StringComparer.Ordinal) { ["db_password"] = "hunter2" };
        var incident = Incident.Create("fp", labels, new Dictionary<string, string>(StringComparer.Ordinal), Now, null, Now)
            .WithDiagnosis("login failed password=hunter2")
            .WithEvidence(LogEvidence.Collected([new EvidenceEntry(Now, "Error", "Database timeout")], truncated: false, Now));

        // Act
        var prompt = _codeAnalysisPromptFactory.Create(incident);

        // Assert
        prompt.Input.ShouldBe(
            "<alert>\ndb_password=[REDACTED:secret]\n</alert>\n"
            + "<diagnosis>\nlogin failed password=[REDACTED:secret]\n</diagnosis>\n"
            + "<logs>\n2026-12-01T10:00:00.0000000+00:00 Error Database timeout\n</logs>");
    }

    #region Arrange

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private readonly CodeAnalysisPromptFactory _codeAnalysisPromptFactory =
        new(new LogRedactor(), Substitute.For<ICodeAnalysisInstructionsProvider>());

    #endregion
}
