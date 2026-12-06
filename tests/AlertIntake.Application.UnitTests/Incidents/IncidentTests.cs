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

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GivenBlankFingerprint_WhenCreate_ThenThrowsArgumentException(string fingerprint)
    {
        // Act
        var act = () => CreateIncident(fingerprint);

        // Assert
        act.ShouldThrow<ArgumentException>();
    }

    [Fact]
    public void GivenNullLabels_WhenCreate_ThenThrowsArgumentNullException()
    {
        // Act
        var act = () => Incident.Create(Fingerprint, null!, Annotations, StartsAt, GeneratorUrl, CreatedAt);

        // Assert
        act.ShouldThrow<ArgumentNullException>();
    }

    #region Arrange

    private const string Fingerprint = "abc123";
    private const string GeneratorUrl = "http://prometheus/graph";
    private static readonly DateTimeOffset StartsAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
    private static readonly IReadOnlyDictionary<string, string> Labels = new Dictionary<string, string>(StringComparer.Ordinal) { ["alertname"] = "High5xx" };
    private static readonly IReadOnlyDictionary<string, string> Annotations = new Dictionary<string, string>(StringComparer.Ordinal) { ["summary"] = "5xx rate high" };

    private static Incident CreateIncident(string fingerprint = Fingerprint) =>
        Incident.Create(fingerprint, Labels, Annotations, StartsAt, GeneratorUrl, CreatedAt);

    #endregion
}
