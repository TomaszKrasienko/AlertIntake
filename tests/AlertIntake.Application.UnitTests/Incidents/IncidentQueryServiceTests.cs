using AlertIntake.Application.Incidents;
using AlertIntake.Application.Incidents.Services.Implementations;
using NSubstitute;
using Shouldly;

namespace AlertIntake.Application.UnitTests.Incidents;

public sealed class IncidentQueryServiceTests
{
    [Fact]
    public void GivenStoredIncidents_WhenGetAll_ThenReturnsThemNewestFirst()
    {
        // Arrange
        _repository.GetAll().Returns([CreateIncident("older", Now), CreateIncident("newer", Now.AddMinutes(1))]);

        // Act
        var result = _sut.GetAll();

        // Assert
        result.Select(incident => incident.Fingerprint).ShouldBe(["newer", "older"]);
    }

    [Fact]
    public void GivenSameCreationTime_WhenGetAll_ThenOrdersByFingerprint()
    {
        // Arrange
        _repository.GetAll().Returns([CreateIncident("b", Now), CreateIncident("a", Now)]);

        // Act
        var result = _sut.GetAll();

        // Assert
        result.Select(incident => incident.Fingerprint).ShouldBe(["a", "b"]);
    }

    [Fact]
    public void GivenUnknownId_WhenGetById_ThenReturnsNotFoundError()
    {
        // Act
        var result = _sut.GetById(Guid.NewGuid());

        // Assert
        result.AsT1.Code.ShouldBe(IncidentErrors.NotFoundCode);
    }

    #region Arrange

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
    private readonly IIncidentRepository _repository = Substitute.For<IIncidentRepository>();
    private readonly IncidentQueryService _sut;

    public IncidentQueryServiceTests() => _sut = new IncidentQueryService(_repository);

    private static Incident CreateIncident(string fingerprint, DateTimeOffset createdAt) =>
        Incident.Create(
            fingerprint,
            new Dictionary<string, string>(StringComparer.Ordinal) { ["service"] = "orders" },
            new Dictionary<string, string>(StringComparer.Ordinal) { ["summary"] = "5xx" },
            createdAt.AddMinutes(-5),
            "http://prometheus/graph",
            createdAt);

    #endregion
}
