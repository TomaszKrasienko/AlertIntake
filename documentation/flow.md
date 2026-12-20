# Flows

## Receive Alertmanager alerts

- **Trigger:** `POST /alerts/alertmanager` (Alertmanager webhook)
- **Result:** one open incident stored and queued for analysis per new firing alert, `202` returned

```mermaid
sequenceDiagram
    actor AM as Alertmanager
    participant EP as Alerts endpoint
    participant S as AlertIntakeService
    participant V as AlertBatchValidator
    participant I as Incident
    participant R as IIncidentRepository
    participant Q as IIncidentQueue

    AM->>EP: POST /alerts/alertmanager
    EP->>S: Intake(batch)
    S->>V: Validate(batch)
    V-->>S: validation result
    alt batch invalid
        S-->>EP: ErrorDto alerts.invalid_batch
        EP-->>AM: 400 problem details with code
    else batch valid
        loop each alert
            alt resolved
                S->>S: count as ignored
            else firing
                S->>I: Create(alert data, now)
                I-->>S: open incident
                S->>R: TryAddOpen(incident)
                alt fingerprint not stored yet
                    R-->>S: true (created)
                    S->>Q: Enqueue(incident id)
                else open incident exists
                    R-->>S: false (duplicate)
                end
            end
        end
        S-->>EP: IntakeResultDto counts
        EP->>EP: log counts only
        EP-->>AM: 202 Accepted
    end
```

### Rules

- One invalid alert rejects the whole batch
- Batch: 1–500 alerts, request body up to 1 MB
- Fingerprint: required, up to 64 characters
- Labels and annotations: up to 64 entries each, values up to 4096 characters
- Resolved alerts do not close incidents
- A stored incident blocks a duplicate whatever its status
- Incidents live in memory until restart
- No authentication

### Source

- `src/Api/AlertIntake.Api/Program.cs`
- `src/Api/AlertIntake.Api/Alertmanager/Mappers/AlertmanagerMappingExtensions.cs`
- `src/Api/AlertIntake.Api/Common/Mappers/CommonMappingExtensions.cs`
- `src/Core/AlertIntake.Application/Alerts/Services/Implementations/AlertIntakeService.cs`
- `src/Core/AlertIntake.Application/Alerts/DTOs/Validators/AlertBatchValidator.cs`
- `src/Core/AlertIntake.Application/Alerts/DTOs/Validators/IncomingAlertValidator.cs`
- `src/Core/AlertIntake.Application/Incidents/Incident.cs`
- `src/Core/AlertIntake.Application/Incidents/InMemoryIncidentRepository.cs`
- `src/Core/AlertIntake.Application/Incidents/Services/Implementations/InMemoryIncidentQueue.cs`

## Collect log evidence for a new incident

- **Trigger:** `AnalysisWorker` takes an incident id from the queue
- **Result:** logs or the reason for having none are saved on the incident, then diagnosis follows

```mermaid
sequenceDiagram
    participant W as AnalysisWorker
    participant P as IncidentProcessor
    participant AR as AnalysisRunner
    participant E as EvidenceExecutor
    participant C as EvidenceCollector
    participant L as LogRetrievalService
    participant R as IIncidentRepository

    W->>P: ProcessAsync(incident id)
    P->>AR: RunAsync(incident id)
    AR->>E: run workflow
    E->>C: CollectAsync(incident id)
    C->>R: GetById
    alt label service missing
        C->>R: TryReplace(evidence not collectable)
    else
        C->>L: GetAsync(service, environment, start time)
        alt request invalid
            C->>R: TryReplace(evidence not collectable)
        else log source failed
            C->>R: TryReplace(NeedsHuman)
        else no entries
            C->>R: TryReplace(evidence: no logs found)
        else
            C->>R: TryReplace(evidence collected)
        end
    end
    opt incident not found or changed, or unexpected exception
        AR-->>P: exception
        P->>R: TryReplace(NeedsHuman, generic reason)
    end
```

### Rules

- Incidents are analyzed one at a time
- Only the labels `service` and `environment` and the start time reach the log query
- No retries
- Queued ids are lost on restart

### Source

- `src/Workflows/AlertIntake.AnalysisWorkflow/Analysis/Workers/AnalysisWorker.cs`
- `src/Workflows/AlertIntake.AnalysisWorkflow/Analysis/Services/Implementations/IncidentProcessor.cs`
- `src/Workflows/AlertIntake.AnalysisWorkflow/Analysis/Services/Implementations/AnalysisRunner.cs`
- `src/Workflows/AlertIntake.AnalysisWorkflow/Analysis/Executors/EvidenceExecutor.cs`
- `src/Core/AlertIntake.Application/Incidents/Services/Implementations/EvidenceCollector.cs`
- `src/Core/AlertIntake.Application/Logs/Services/Implementations/LogRetrievalService.cs`

## Diagnose an incident

- **Trigger:** the evidence step of the analysis workflow finishes
- **Result:** the incident is `Diagnosed`, `NeedsSourceCode` or `NeedsHuman`

```mermaid
sequenceDiagram
    participant E as DiagnosisExecutor
    participant S as DiagnosisService
    participant R as IIncidentRepository
    participant F as DiagnosisPromptFactory
    participant M as OpenAiCompatibleModel
    participant Z as OpenCode Zen

    E->>S: DiagnoseAsync(incident id)
    S->>R: GetById
    alt incident not Open
        S-->>E: incident unchanged
    else no collected logs
        S->>R: TryReplace(NeedsHuman, why there are no logs)
    else logs collected
        S->>F: Create(incident)
        F-->>S: instructions and redacted alert and logs
        S->>M: CompleteAsync(prompt)
        M->>Z: POST chat/completions
        Z-->>M: answer or failure
        alt model call failed or answer unreadable
            S->>R: TryReplace(NeedsHuman, reason)
        else outcome Diagnosed
            S->>R: TryReplace(Diagnosed, cause)
        else outcome NeedsSourceCode
            S->>R: TryReplace(NeedsSourceCode, cause)
        else outcome NeedsHuman
            S->>R: TryReplace(NeedsHuman, cause)
        end
    end
```

### Rules

- One model call, no retries, no tools
- Only labels, annotations and log evidence are sent, after redaction
- Alert part of the prompt is cut to 4000 characters, the cause to 2000
- Only the three outcome names are accepted
- Model call timeout: `Model:Timeout` (60 s in `appsettings.json`)
- Missing or invalid settings stop the start

### Source

- `src/Workflows/AlertIntake.AnalysisWorkflow/Analysis/Executors/DiagnosisExecutor.cs`
- `src/Workflows/AlertIntake.AnalysisWorkflow/Diagnoses/Services/Implementations/DiagnosisService.cs`
- `src/Workflows/AlertIntake.AnalysisWorkflow/Diagnoses/Services/Implementations/DiagnosisPromptFactory.cs`
- `src/Workflows/AlertIntake.AnalysisWorkflow/Diagnoses/Services/Implementations/DiagnosisInstructionsProvider.cs`
- `src/Workflows/AlertIntake.AnalysisWorkflow/Diagnoses/Prompts/diagnosis.md`
- `src/Workflows/AlertIntake.AnalysisWorkflow/Diagnoses/Mappers/DiagnosisMappingExtensions.cs`
- `src/Workflows/AlertIntake.AnalysisWorkflow/Models/OpenAiCompatible/OpenAiCompatibleModel.cs`
- `src/Core/AlertIntake.Application/Logs/Services/Implementations/LogRedactor.cs`

## View saved alerts

- **Trigger:** `GET /alerts`, `GET /alerts/{id}`, or the Alerts tab in the UI
- **Result:** the list of incidents, or one with its evidence and diagnosis

```mermaid
sequenceDiagram
    actor H as Human
    participant UI as Alerts tab
    participant C as AlertClient
    participant EP as Alerts endpoints
    participant S as IncidentQueryService
    participant R as IIncidentRepository

    H->>UI: open tab or Refresh
    UI->>C: GetAllAsync
    C->>EP: GET /alerts
    EP->>S: GetAll
    S->>R: GetAll
    S-->>EP: newest first
    EP-->>C: 200 list
    H->>UI: Details
    UI->>C: GetByIdAsync(id)
    C->>EP: GET /alerts/{id}
    EP->>S: GetById(id)
    S->>R: GetById
    alt unknown id
        EP-->>C: 404 incidents.not_found
    else found
        EP-->>C: 200 details with evidence and diagnosis
    end
    opt API unreachable or bad answer
        C-->>UI: ErrorDto
    end
```

### Rules

- Alert content is returned as stored, without redaction
- No paging, filtering or authentication

### Source

- `src/Ui/AlertIntake.Ui/Components/Pages/Alerts.razor`
- `src/Ui/AlertIntake.Ui/Alerts/Services/Implementations/AlertClient.cs`
- `src/Api/AlertIntake.Api/Program.cs`
- `src/Core/AlertIntake.Application/Incidents/Services/Implementations/IncidentQueryService.cs`

## Retrieve logs

- **Trigger:** `GET /logs?service=&environment=&at=` (the evidence step calls the same service)
- **Result:** redacted, size-limited logs of a service around a moment

```mermaid
sequenceDiagram
    actor C as Caller
    participant EP as Logs endpoint
    participant S as LogRetrievalService
    participant L as SeqLogSource
    participant Seq as Seq
    participant Red as LogRedactor
    participant T as LogTrimmer
    participant P as ILogLimitsConfigurationProvider

    C->>EP: GET /logs
    EP->>S: GetAsync(request)
    alt request invalid
        S-->>EP: ErrorDto logs.invalid_request
        EP-->>C: 400 with code
    else valid
        S->>P: window, level and line limit
        S->>L: QueryAsync(window, level, limit)
        L->>Seq: GET api/events
        alt Seq failed
            L-->>S: ErrorDto
            EP-->>C: 503 with code
        else
            S->>Red: Redact(entries)
            S->>T: Trim(entries)
            T->>P: line, length and size limits
            EP-->>C: 200 entries and truncated flag
        end
    end
```

### Rules

- Limits are the `Logs` settings, read through `ILogLimitsConfigurationProvider` (implemented in Infrastructure)
- Window: 15 minutes before to 5 minutes after, level `Warning` and above
- At most 200 lines, 2000 characters per line, 32 KB in total
- Service and environment: letters, digits, `.`, `_`, `-`, up to 128 characters
- Redaction is best-effort pattern matching
- No authentication

### Source

- `src/Api/AlertIntake.Api/Program.cs`
- `src/Core/AlertIntake.Application/Logs/Services/Implementations/LogRetrievalService.cs`
- `src/Infrastructure/AlertIntake.Infrastructure/Logs/Seq/SeqLogSource.cs`
- `src/Core/AlertIntake.Application/Logs/Services/Implementations/LogRedactor.cs`
- `src/Core/AlertIntake.Application/Logs/Services/Implementations/LogTrimmer.cs`
- `src/Core/AlertIntake.Application/Logs/Services/ILogLimitsConfigurationProvider.cs`
- `src/Infrastructure/AlertIntake.Infrastructure/Logs/Services/Implementations/LogLimitsConfigurationProvider.cs`
