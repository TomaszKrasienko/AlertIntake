using FluentValidation;

namespace AlertIntake.Infrastructure.SourceCode.Validators;

public sealed class SourceCodeOptionsValidator : AbstractValidator<SourceCodeOptions>
{
    private const string WorkingDirectoryRequiredMessage = "SourceCode:WorkingDirectory is not configured.";
    private const string UrlInvalidMessageSuffix = "Url must be an absolute https or file URL without user information.";
    private const string RefInvalidMessageSuffix = "Ref must not start with '-'.";
    private const string SubdirectoryInvalidMessageSuffix = "Subdirectory must be a relative path inside the repository.";
    private const string ParentSegment = "..";

    public SourceCodeOptionsValidator()
    {
        RuleFor(options => options.WorkingDirectory).NotEmpty()
            .WithErrorCode(SourceCodeOptionsErrors.WorkingDirectoryRequiredCode).WithMessage(WorkingDirectoryRequiredMessage);
        RuleForEach(options => options.Repositories)
            .Must(repository => IsSupportedUrl(repository.Value.Url))
            .WithErrorCode(SourceCodeOptionsErrors.UrlInvalidCode)
            .WithMessage((_, repository) => ToMessage(repository.Key, UrlInvalidMessageSuffix));
        RuleForEach(options => options.Repositories)
            .Must(repository => IsSafeRef(repository.Value.Ref))
            .WithErrorCode(SourceCodeOptionsErrors.RefInvalidCode)
            .WithMessage((_, repository) => ToMessage(repository.Key, RefInvalidMessageSuffix));
        RuleForEach(options => options.Repositories)
            .Must(repository => IsInsideRepository(repository.Value.Subdirectory))
            .WithErrorCode(SourceCodeOptionsErrors.SubdirectoryInvalidCode)
            .WithMessage((_, repository) => ToMessage(repository.Key, SubdirectoryInvalidMessageSuffix));
    }

    private static string ToMessage(string service, string suffix)
        => $"{SourceCodeOptions.SectionName}:Repositories:{service}:{suffix}";

    private static bool IsSupportedUrl(string value)
        => Uri.TryCreate(value, UriKind.Absolute, out var url)
        && (string.Equals(url.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal)
            || string.Equals(url.Scheme, Uri.UriSchemeFile, StringComparison.Ordinal))
        && value.StartsWith($"{url.Scheme}{Uri.SchemeDelimiter}", StringComparison.OrdinalIgnoreCase)
        && url.UserInfo.Length == 0;

    private static bool IsSafeRef(string? value)
        => value is null || !value.StartsWith('-');

    private static bool IsInsideRepository(string? value)
        => value is null
        || (!Path.IsPathRooted(value) && !value.Split('/', '\\').Contains(ParentSegment, StringComparer.Ordinal));
}
