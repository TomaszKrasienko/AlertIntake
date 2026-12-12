# Flows

## Receive Alertmanager alerts

- **Trigger:** `POST /alerts/alertmanager` (Alertmanager webhook)
- **Result:** one open incident stored per new firing alert, `202` returned

```mermaid
sequenceDiagram
    actor AM as Alertmanager
    participant EP as Alerts endpoint
    participant S as AlertIntakeService
    participant V as AlertBatchValidator
    participant I as Incident
    participant R as IIncidentRepository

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
