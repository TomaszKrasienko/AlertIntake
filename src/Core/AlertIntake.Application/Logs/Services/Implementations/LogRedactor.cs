using System.Text.RegularExpressions;
using AlertIntake.Application.Logs.DTOs;

namespace AlertIntake.Application.Logs.Services.Implementations;

/// <summary>Replaces known secret and personal data patterns in log messages with typed markers. Best effort.</summary>
public sealed partial class LogRedactor
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant;
    private const int TimeoutMilliseconds = 100;
    private const string JwtReplacement = "[REDACTED:jwt]";
    private const string BearerTokenReplacement = "${scheme}[REDACTED:token]";
    private const string UrlPasswordReplacement = "${prefix}[REDACTED:secret]@";
    private const string SecretKeyValueReplacement = "${key}[REDACTED:secret]";
    private const string EmailReplacement = "[REDACTED:email]";
    private const string CardNumberReplacement = "[REDACTED:card]";
    private const string IpV4AddressReplacement = "[REDACTED:ip]";
    private const string TimeoutReplacement = "[REDACTED:timeout]";

    public IReadOnlyList<LogEntryDto> Redact(IReadOnlyList<LogEntryDto> entries) =>
        entries.Select(entry => entry with { Message = RedactText(entry.Message) }).ToArray();

    public string RedactText(string message)
    {
        try
        {
            var result = Jwt().Replace(message, JwtReplacement);
            result = BearerToken().Replace(result, BearerTokenReplacement);
            result = UrlPassword().Replace(result, UrlPasswordReplacement);
            result = SecretKeyValue().Replace(result, SecretKeyValueReplacement);
            result = Email().Replace(result, EmailReplacement);
            result = CardNumber().Replace(result, CardNumberReplacement);
            return IpV4Address().Replace(result, IpV4AddressReplacement);
        }
        catch (RegexMatchTimeoutException)
        {
            // fail closed: an unchecked message never leaves the use case
            return TimeoutReplacement;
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
