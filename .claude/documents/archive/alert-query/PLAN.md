# alert-query: implementation plan

## Overview
- **Goal:** let a developer see the saved alerts, as a list and one by id, through the API and a UI tab.
- **Readiness today:** Partial. Storage, service, endpoint and UI patterns exist; the read path does not.
- **Approach:**
  - Query service in `Application/Incidents` (domain name `Incident`); routes stay under `/alerts`.
  - `GET /alerts` and `GET /alerts/{id:guid}`; unknown id gives `404` with `code = incidents.not_found`.
  - UI area `Alerts/`: typed client, pure view mappers (unit tested), one page with in-page details.
  - No paging, filtering, redaction or authentication.

## Architecture

```mermaid
flowchart LR
    P[Alerts page] --> C[AlertClient]
    C -- "GET /alerts, /alerts/{id}" --> E[Minimal API]
    E --> Q[IIncidentQueryService]
    Q --> R[(IIncidentRepository)]
```

## Steps

### Step 1: Query service and lookup by id
**Goal:** the application can return all incidents (newest first) or one by id.

**Unit tests first:** `tests/AlertIntake.Application.UnitTests/Incidents/IncidentQueryServiceTests.cs` (new)

Only ordering and not-found are unit tested. Fetching, field mapping and the empty result are covered by the integration tests of step 2 (`testing.md`: no unit tests for simple queries).
```csharp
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
```

**Implementation** (all under `src/Core/AlertIntake.Application/`)
- `Incidents/IIncidentRepository.cs` (modified): `Incident? GetById(Guid id);`
- `Incidents/InMemoryIncidentRepository.cs` (modified):
  ```csharp
  public Incident? GetById(Guid id) => _openByFingerprint.Values.FirstOrDefault(incident => incident.Id == id);
  ```
- `Incidents/IncidentErrors.cs` (new): `public const string NotFoundCode = "incidents.not_found";`
- `Incidents/DTOs/IncidentDto.cs` (new):
  ```csharp
  public sealed record IncidentDto(
      Guid Id,
      string Fingerprint,
      IncidentStatus Status,
      IReadOnlyDictionary<string, string> Labels,
      IReadOnlyDictionary<string, string> Annotations,
      DateTimeOffset StartsAt,
      string? GeneratorUrl,
      DateTimeOffset CreatedAt);
  ```
- `Incidents/Mappers/IncidentsMappingExtensions.cs` (new): `ToDto(this Incident incident)`.
- `Incidents/Services/IIncidentQueryService.cs` (new):
  ```csharp
  public interface IIncidentQueryService
  {
      IReadOnlyList<IncidentDto> GetAll();

      OneOf<IncidentDto, ErrorDto> GetById(Guid id);
  }
  ```
- `Incidents/Services/Implementations/IncidentQueryService.cs` (new):
  ```csharp
  public sealed class IncidentQueryService(IIncidentRepository repository) : IIncidentQueryService
  {
      public IReadOnlyList<IncidentDto> GetAll() =>
          repository.GetAll()
              .OrderByDescending(incident => incident.CreatedAt)
              .ThenBy(incident => incident.Fingerprint, StringComparer.Ordinal)
              .Select(incident => incident.ToDto())
              .ToArray();

      public OneOf<IncidentDto, ErrorDto> GetById(Guid id)
      {
          var incident = repository.GetById(id);
          if (incident is null)
          {
              return new ErrorDto(IncidentErrors.NotFoundCode, "Alert was not found.",
                  new Dictionary<string, string[]>(StringComparer.Ordinal));
          }

          return incident.ToDto();
      }
  }
  ```
- `DependencyInjection.cs` (modified): `services.AddSingleton<IIncidentQueryService, IncidentQueryService>();`

**Verify:** `dotnet test tests/AlertIntake.Application.UnitTests --filter "FullyQualifiedName~IncidentQueryServiceTests"` green.

### Step 2: API endpoints
**Goal:** `GET /alerts` and `GET /alerts/{id}`.

The API has no unit test project, so this step starts with integration tests (mappers are covered by them).

**Tests first:** `tests/AlertIntake.Api.IntegrationTests/AlertQueryEndpointTests.cs` (new)
```csharp
[Fact]
public async Task GivenSavedAlert_WhenGetAlerts_ThenListContainsIt();

[Fact]
public async Task GivenSavedAlert_WhenGetById_ThenReturnsAllData();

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

// in #region Arrange
private sealed record ProblemBody(string Code);
```

`tests/AlertIntake.Api.IntegrationTests/EmptyAlertStoreEndpointTests.cs` (new, separate class so the factory has an empty store)
```csharp
[Fact]
public async Task GivenNothingSaved_WhenGetAlerts_Then200AndEmptyList();
```

**Implementation** (all under `src/Api/AlertIntake.Api/`)
- `Incidents/DTOs/IncidentResponseDto.cs` (new): same fields as `IncidentDto`, `Status` as `string`.
- `Incidents/Mappers/IncidentsMappingExtensions.cs` (new): `ToResponse(this IncidentDto incident)`.
- `Common/Mappers/CommonMappingExtensions.cs` (modified):
  ```csharp
  public static IResult ToNotFoundProblem(this ErrorDto error) =>
      Results.Problem(
          error.Message,
          statusCode: StatusCodes.Status404NotFound,
          extensions: new Dictionary<string, object?>(StringComparer.Ordinal) { ["code"] = error.Code });
  ```
- `Program.cs` (modified):
  ```csharp
  app.MapGet("/alerts", (IIncidentQueryService incidents) =>
      Results.Ok(incidents.GetAll().Select(incident => incident.ToResponse())));

  app.MapGet("/alerts/{id:guid}", (Guid id, IIncidentQueryService incidents) =>
  {
      var outcome = incidents.GetById(id);

      if (outcome.TryPickT1(out var error, out var incident))
      {
          return error.ToNotFoundProblem();
      }

      return Results.Ok(incident.ToResponse());
  });
  ```

**Verify:** `dotnet test tests/AlertIntake.Api.IntegrationTests` green.

### Step 3: UI data access and view state
**Goal:** the UI can read alerts and tell apart loaded, empty and unavailable.

**Unit tests first**
- `tests/AlertIntake.Ui.UnitTests/Alerts/AlertsMappingExtensionsTests.cs` (new)
  ```csharp
  [Fact]
  public void GivenAlerts_WhenToListState_ThenLoaded();

  [Fact]
  public void GivenNoAlerts_WhenToListState_ThenEmpty();

  [Fact]
  public void GivenError_WhenToListState_ThenUnavailableWithError();
  ```
- `tests/AlertIntake.Ui.UnitTests/Common/Mappers/CommonMappingExtensionsTests.cs` (new)
  ```csharp
  [Fact]
  public void GivenProblemWithCode_WhenToErrorDto_ThenKeepsCodeAndDetail();

  [Fact]
  public void GivenProblemWithoutCode_WhenToErrorDto_ThenUsesFallbackCode();
  ```

**Implementation** (all under `src/Ui/AlertIntake.Ui/`)
- `Testing/DTOs/ProblemResponseDto.cs` → `Common/DTOs/ProblemResponseDto.cs` (moved, both clients use it).
- `Common/Mappers/CommonMappingExtensions.cs` (new): `ToErrorDto` taken from the private `TestAlertSender.ToError`.
  ```csharp
  public static ErrorDto ToErrorDto(this ProblemResponseDto? problem, HttpStatusCode statusCode, string fallbackCode);
  ```
- `Testing/Services/Implementations/TestAlertSender.cs` (modified): use the mapper.
- `Alerts/DTOs/AlertDto.cs` (new): mirrors `IncidentResponseDto`.
- `Alerts/Enums/AlertListStatus.cs` (new): `Loaded`, `Empty`, `Unavailable`.
- `Alerts/DTOs/AlertListStateDto.cs` (new):
  ```csharp
  public sealed record AlertListStateDto(AlertListStatus Status, IReadOnlyList<AlertDto> Alerts, ErrorDto? Error);
  ```
- `Alerts/Mappers/AlertsMappingExtensions.cs` (new):
  ```csharp
  public static AlertListStateDto ToListState(this OneOf<IReadOnlyList<AlertDto>, ErrorDto> outcome);
  ```
- `Alerts/AlertErrors.cs` (new): `alerts.api_unreachable`, `alerts.unexpected_response`.
- `Alerts/Services/IAlertClient.cs` (new):
  ```csharp
  public interface IAlertClient
  {
      Task<OneOf<IReadOnlyList<AlertDto>, ErrorDto>> GetAllAsync(CancellationToken cancellationToken);

      Task<OneOf<AlertDto, ErrorDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken);
  }
  ```
- `Alerts/Services/Implementations/AlertClient.cs` (new): relative `alerts` and `alerts/{id}`; maps `HttpRequestException` and timeouts to `api_unreachable`, `JsonException` and non-success answers to an error. Not unit tested (`testing.md`).
- `Program.cs` (modified): register the client with the same base address as `TestAlertSender` (one shared local function).

**Verify:** `dotnet test tests/AlertIntake.Ui.UnitTests` green (existing `TestAlertSenderTests` included).

### Step 4: Alerts tab
**Goal:** list with Refresh and details of the selected row.

**Unit tests first:** `AlertsMappingExtensionsTests.cs` (modified)
```csharp
[Fact]
public void GivenAlertWithLabels_WhenToRow_ThenShowsAlertNameAndService();

[Fact]
public void GivenAlertWithoutLabels_WhenToRow_ThenShowsDash();
```

**Implementation**
- `Alerts/DTOs/AlertRowDto.cs` (new): `Id`, `AlertName`, `Service`, `Status`, `StartsAt`, `CreatedAt`.
- `Alerts/Mappers/AlertsMappingExtensions.cs` (modified): `ToRow(this AlertDto alert)`.
- `Components/Layout/MainLayout.razor` (modified):
  ```razor
  <NavLink class="tab" href="alerts">Alerts</NavLink>
  ```
- `Components/Pages/Alerts.razor` and `Alerts.razor.css` (new):
  ```razor
  @page "/alerts"
  @rendermode @(new InteractiveServerRenderMode(prerender: false))
  @implements IDisposable
  @inject IAlertClient Client

  <h1>Alerts</h1>
  <button type="button" @onclick="LoadAsync">Refresh</button>
  @* loading / unavailable (code + message) / "No alerts saved." / table of rows *@
  @* selected row: all fields, every label and annotation; GeneratorUrl as plain text, no link *@

  @code {
      protected override Task OnInitializedAsync() => LoadAsync();

      private async Task SelectAsync(Guid id); // Client.GetByIdAsync, shows details or the error
  }
  ```
  All values rendered with `@` (escaped); no `MarkupString`. Refresh clears the selection. Disposal cancels running requests.

**Verify:** `dotnet test tests/AlertIntake.Ui.UnitTests` green; then manually, with API and UI running: empty list, send an alert from Testing workflow, Refresh, open details, stop the API, Refresh shows "unavailable".

### Step 5: Update README.md
**Goal:** documented behaviour matches the code.

**Tests first:** none, documentation only.

**Implementation:** `README.md` (modified): add the two GET endpoints (ordering, `404` code, no auth, no redaction, trusted network only) and the Alerts tab in the UI description.

**Verify:** `dotnet test AlertIntake.slnx` green; README matches `Program.cs`.

## Success criteria coverage

| Success criterion | Covered by (step / test) |
|-------------------|--------------------------|
| List has every saved alert, newest first | 1 / `GivenStoredIncidents_WhenGetAll_ThenReturnsThemNewestFirst` |
| Nothing saved → successful empty result | 2 / `GivenNothingSaved_WhenGetAlerts_Then200AndEmptyList` |
| Fetch by id with all data | 2 / `GivenSavedAlert_WhenGetById_ThenReturnsAllData` |
| Unknown id → not found with code | 2 / `GivenUnknownId_WhenGetById_Then404WithErrorCode` |
| No extra entries for duplicates and resolved | existing intake tests |
| Tab loads on open and on Refresh | 4 / manual check |
| Row selection shows full details fetched by id | 4 / manual check |
| Loaded, empty, unavailable told apart | 3 / `ToListState` tests; client mapping by manual check |
| Alert content shown as plain text | 4 / manual check (Razor escaping) |
| Reading changes nothing | 1 / service only calls read methods (review) |

## Risks and mitigations
- Alerts from one batch share `CreatedAt` → ordered by fingerprint inside the batch.
- `log-evidence` also plans `GetById` and `IncidentErrors` and changes `Incident` → it reuses the ones from step 1 and extends the DTOs; update its `PLAN.md` when it resumes.
- No authentication or redaction → trusted network only, documented in README.
- No UI component tests → logic kept in mappers, page checked manually.

## Open questions
- None identified.
