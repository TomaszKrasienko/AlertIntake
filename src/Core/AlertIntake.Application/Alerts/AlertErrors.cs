namespace AlertIntake.Application.Alerts;

public static class AlertErrors
{
    public const string FingerprintRequiredCode = "alerts.fingerprint_required";
    public const string FingerprintTooLongCode = "alerts.fingerprint_too_long";
    public const string StatusInvalidCode = "alerts.status_invalid";
    public const string LabelsOutOfLimitsCode = "alerts.labels_out_of_limits";
    public const string AnnotationsOutOfLimitsCode = "alerts.annotations_out_of_limits";
    public const string BatchEmptyCode = "alerts.batch_empty";
    public const string BatchTooLargeCode = "alerts.batch_too_large";
    public const string InvalidBatchCode = "alerts.invalid_batch";
}
