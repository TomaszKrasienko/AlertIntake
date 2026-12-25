using System.Text;
using AlertIntake.Infrastructure.SourceCode.DTOs;

namespace AlertIntake.Infrastructure.SourceCode.Mappers;

public static class GitCommandMappingExtensions
{
    private const string TerminalPromptVariable = "GIT_TERMINAL_PROMPT";
    private const string ConfigCountVariable = "GIT_CONFIG_COUNT";
    private const string ConfigKeyVariable = "GIT_CONFIG_KEY_0";
    private const string ConfigValueVariable = "GIT_CONFIG_VALUE_0";
    private const string Disabled = "0";
    private const string SingleConfigEntry = "1";
    private const string ExtraHeaderKey = "http.extraHeader";
    private const string AuthorizationHeaderPrefix = "Authorization: Basic ";
    private const string TokenUser = "x-access-token";

    /// <summary>
    /// A shallow clone without symbolic links. The token travels only in the environment of the process,
    /// so it is not part of the arguments, the URL or the configuration of the clone.
    /// </summary>
    public static GitCommandDto ToCloneCommand(this RepositoryOptions repository, string directory)
    {
        List<string> arguments = ["clone", "--depth", "1", "-c", "core.symlinks=false"];
        if (!string.IsNullOrEmpty(repository.Ref))
        {
            arguments.AddRange(["--branch", repository.Ref]);
        }

        arguments.AddRange(["--", repository.Url, directory]);

        var environment = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [TerminalPromptVariable] = Disabled
        };
        if (!string.IsNullOrWhiteSpace(repository.AccessToken))
        {
            var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{TokenUser}:{repository.AccessToken}"));
            environment[ConfigCountVariable] = SingleConfigEntry;
            environment[ConfigKeyVariable] = ExtraHeaderKey;
            environment[ConfigValueVariable] = $"{AuthorizationHeaderPrefix}{credentials}";
        }

        return new GitCommandDto(arguments, environment);
    }
}
