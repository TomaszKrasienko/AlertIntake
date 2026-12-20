using AlertIntake.AnalysisWorkflow.Diagnoses.Enums;

namespace AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;

public sealed record DiagnosisDto(DiagnosisOutcome Outcome, string Cause);
