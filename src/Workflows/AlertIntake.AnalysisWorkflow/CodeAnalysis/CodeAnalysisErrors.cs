namespace AlertIntake.AnalysisWorkflow.CodeAnalysis;

public static class CodeAnalysisErrors
{
    public const string InstructionsPathRequiredCode = "code_analysis.instructions_path_required";
    public const string InstructionsFileMissingCode = "code_analysis.instructions_file_missing";
    public const string LimitNotPositiveCode = "code_analysis.limit_not_positive";

    public const string UnreadableAnswerCode = "code_analysis.unreadable_answer";
    public const string UnreadableAnswerMessage = "The model answer of the code analysis was unreadable.";

    public const string LimitReachedCode = "code_analysis.limit_reached";
    public const string LimitReachedMessage = "The code analysis reached its limit of tool calls or read data.";

    public const string PathForbiddenCode = "code_analysis.path_forbidden";
    public const string PathForbiddenMessage = "The path is outside of the repository or not allowed.";

    public const string PathNotFoundCode = "code_analysis.path_not_found";
    public const string PathNotFoundMessage = "The path does not exist.";
}
