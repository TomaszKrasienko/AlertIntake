# Formatting

## AAA

Every test has `// Arrange`, `// Act` and `// Assert`. A section with nothing to do may be omitted, but `// Act` and `// Assert` are always separate. These markers are the only `//` comments allowed.

## `#region Arrange` at the bottom

Fields, constants, the constructor and helpers go in `#region Arrange` after the last test, so that tests read top-down as specifications and plumbing stays out of the way.

```csharp
public sealed class AnalysisRunnerTests
{
    [Fact]
    public async Task GivenIncident_WhenRun_ThenCollectsEvidence()
    {
        // Arrange
        _evidenceCollector.CollectAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateIncident());

        // Act
        await _analysisRunner.RunAsync(_incidentId, CancellationToken.None);

        // Assert
        await _evidenceCollector.Received(1).CollectAsync(_incidentId, Arg.Any<CancellationToken>());
    }

    #region Arrange

    private readonly Guid _incidentId = Guid.NewGuid();
    private readonly IEvidenceCollector _evidenceCollector = Substitute.For<IEvidenceCollector>();
    private readonly IDiagnosisService _diagnosisService = Substitute.For<IDiagnosisService>();
    private readonly AnalysisRunner _analysisRunner;

    public AnalysisRunnerTests()
    {
        _diagnosisService.DiagnoseAsync(_incidentId, Arg.Any<CancellationToken>()).Returns(CreateIncident());
        _analysisRunner = new AnalysisRunner(
            new EvidenceExecutor(_evidenceCollector, NullLogger<EvidenceExecutor>.Instance),
            new DiagnosisExecutor(_diagnosisService, NullLogger<DiagnosisExecutor>.Instance));
    }

    private static Incident CreateIncident()
        => Incident.Create("fp", new Dictionary<string, string>(StringComparer.Ordinal),
            new Dictionary<string, string>(StringComparer.Ordinal), DateTimeOffset.UnixEpoch, null, DateTimeOffset.UnixEpoch);

    #endregion
}
```

## Arrange stays visible in the test

A reader must see what the test sets up without jumping to private methods. What makes a scenario distinct is written or passed inline in the test. Helpers only build shared plumbing.

```csharp
var options = CreateOptionsWithRepository(new RepositoryOptions { Url = RepositoryUrl, Ref = "--upload-pack=x" });
```

## Code style

- Braces on every `if`/`else`/loop body, one statement per line.
- `=>` of an expression-bodied member starts its own indented line; a short lambda such as `x => x.Name` stays on one line.
- No magic strings: repeated or meaningful literals become `const string` at the top of `#region Arrange`.
- No comments explaining code; rename or extract instead.
- One top-level type per file; a private nested record used by the test class is allowed.

## Build rules

`TreatWarningsAsErrors`, `EnforceCodeStyleInBuild` and Meziantou.Analyzer apply to tests: fix warnings, do not suppress them. Package versions live in `Directory.Packages.props`; shared test settings (xUnit, Shouldly, `using Xunit`) in `tests/Directory.Build.props`.
