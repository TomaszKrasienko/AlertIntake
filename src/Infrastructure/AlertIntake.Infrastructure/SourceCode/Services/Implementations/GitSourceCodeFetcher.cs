using System.ComponentModel;
using System.Diagnostics;
using AlertIntake.Application.Common;
using AlertIntake.Application.SourceCode;
using AlertIntake.Application.SourceCode.Services;
using AlertIntake.Infrastructure.SourceCode.DTOs;
using AlertIntake.Infrastructure.SourceCode.Mappers;
using Microsoft.Extensions.Options;
using OneOf;

namespace AlertIntake.Infrastructure.SourceCode.Services.Implementations;

/// <summary>
/// Fetches code with <c>git clone</c> into a new directory per call. The output of git may contain the URL
/// or credentials, so it is discarded and errors carry fixed messages.
/// </summary>
public sealed class GitSourceCodeFetcher(IOptions<SourceCodeOptions> options) : ISourceCodeFetcher
{
    private const string GitExecutable = "git";
    private const string DirectoryNameFormat = "N";

    public async Task<OneOf<SourceCheckout, ErrorDto>> FetchAsync(string service, CancellationToken cancellationToken)
    {
        if (!options.Value.Repositories.TryGetValue(service, out var repository))
        {
            return Error(SourceCodeErrors.RepositoryNotConfiguredCode, SourceCodeErrors.RepositoryNotConfiguredMessage);
        }

        var workingDirectory = Path.Combine(AppContext.BaseDirectory, options.Value.WorkingDirectory);
        Directory.CreateDirectory(workingDirectory);
        var directory = Path.Combine(workingDirectory, Guid.NewGuid().ToString(DirectoryNameFormat));

        var fetched = false;
        try
        {
            if (!await RunAsync(repository.ToCloneCommand(directory), cancellationToken).ConfigureAwait(false))
            {
                return FetchFailed();
            }

            var rootPath = Path.Combine(directory, repository.Subdirectory ?? string.Empty);
            if (!Directory.Exists(rootPath))
            {
                return FetchFailed();
            }

            fetched = true;
            return new SourceCheckout(rootPath, () => Delete(directory));
        }
        finally
        {
            if (!fetched)
            {
                await Delete(directory).ConfigureAwait(false);
            }
        }
    }

    private async Task<bool> RunAsync(GitCommandDto command, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(GitExecutable, command.Arguments)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var variable in command.Environment)
        {
            startInfo.Environment[variable.Key] = variable.Value;
        }

        using var process = new Process { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        catch (Win32Exception)
        {
            return false;
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.Value.CloneTimeout);
        try
        {
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            return false;
        }

        return process.ExitCode == 0;
    }

    private static ValueTask Delete(string directory)
    {
        var clone = new DirectoryInfo(directory);
        if (clone.Exists)
        {
            foreach (var file in clone.EnumerateFiles("*", SearchOption.AllDirectories))
            {
                file.Attributes = FileAttributes.Normal;
            }

            clone.Delete(recursive: true);
        }

        return ValueTask.CompletedTask;
    }

    private static ErrorDto FetchFailed()
        => Error(SourceCodeErrors.FetchFailedCode, SourceCodeErrors.FetchFailedMessage);

    private static ErrorDto Error(string code, string message)
        => new(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal));
}
