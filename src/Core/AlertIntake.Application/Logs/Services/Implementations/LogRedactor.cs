using System.Text.RegularExpressions;
using AlertIntake.Application.Logs.DTOs;

namespace AlertIntake.Application.Logs.Services.Implementations;

/// <summary>Replaces known secret and personal data patterns in log messages with typed markers. Best effort.</summary>
public sealed partial class LogRedactor
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant;
    private const int TimeoutMilliseconds = 100;

    public IReadOnlyList<LogEntryDto> Redact(IReadOnlyList<LogEntryDto> entries) =>
        entries.Select(entry => entry with { Message = RedactText(entry.Message) }).ToArray();

    public string RedactText(string message)
    {
        try
        {
            var result = Jwt().Replace(message, "[REDACTED:jwt]");
            result = BearerToken().Replace(result, "${scheme}[REDACTED:token]");
            result = UrlPassword().Replace(result, "${prefix}[REDACTED:secret]@");
            result = SecretKeyValue().Replace(result, "${key}[REDACTED:secret]");
            result = Email().Replace(result, "[REDACTED:email]");
            result = CardNumber().Replace(result, "[REDACTED:card]");
            return IpV4Address().Replace(result, "[REDACTED:ip]");
        }
        catch (RegexMatchTimeoutException)
        {
            // fail closed: an unchecked message never leaves the use case
            return "[REDACTED:timeout]";
        }
    }

    [GeneratedRegex(@"\beyJ[\w-]+\.[\w-]+\.[\w-]+", Options, TimeoutMilliseconds)]
    private static partial Regex Jwt();

    [GeneratedRegex(@"(?<scheme>\bBearer\s+)[\w.~+/=-]+", Options, TimeoutMilliseconds)]
    private static partial Regex BearerToken();

    [GeneratedRegex(@"(?<prefix>\b[a-z][a-z0-9+.-]*://[^/\s:@]*:)[^/\s@]+@", Options, TimeoutMilliseconds)]
    private static partial Regex UrlPassword();

    [GeneratedRegex("""(?<key>(password|passwd|pwd|secret|api[_-]?key|access[_-]?key|token)"?\s*[=:]\s*"?)[^\s"';,&]+""", Options, TimeoutMilliseconds)]
    private static partial Regex SecretKeyValue();

    [GeneratedRegex(@"\b[\w.%+-]+@[a-z0-9-]+(\.[a-z0-9-]+)+", Options, TimeoutMilliseconds)]
    private static partial Regex Email();

    [GeneratedRegex(@"\b\d([ -]?\d){13,18}\b", Options, TimeoutMilliseconds)]
    private static partial Regex CardNumber();

    [GeneratedRegex(@"\b(\d{1,3}\.){3}\d{1,3}\b", Options, TimeoutMilliseconds)]
    private static partial Regex IpV4Address();
}
