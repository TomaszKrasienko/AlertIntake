using System.Diagnostics;
using AlertIntake.Application.SourceCode;
using AlertIntake.Infrastructure.SourceCode;
using AlertIntake.Infrastructure.SourceCode.Services.Implementations;
using Microsoft.Extensions.Options;
using Shouldly;

namespace AlertIntake.Api.IntegrationTests;

public sealed class GitSourceCodeFetcherTests : IAsyncLifetime
{
    [Fact]
    public async Task GivenConfiguredRepository_WhenFetch_ThenCheckoutContainsFiles()
    {
        // Arrange
        var gitSourceCodeFetcher = CreateFetcherForLocalRepository(repositoryRef: null);

        // Act
        var outcome = await gitSourceCodeFetcher.FetchAsync(Service, CancellationToken.None);

        // Assert
        var checkout = outcome.AsT0;
        await using (checkout)
        {
            var content = await File.ReadAllTextAsync(Path.Combine(checkout.RootPath, FileName));
            content.ShouldBe(FileContent);
        }
    }

    [Fact]
    public async Task GivenCheckout_WhenDisposed_ThenDirectoryIsRemoved()
    {
        // Arrange
        var gitSourceCodeFetcher = CreateFetcherForLocalRepository(repositoryRef: null);
        var outcome = await gitSourceCodeFetcher.FetchAsync(Service, CancellationToken.None);
        var checkout = outcome.AsT0;

        // Act
        await checkout.DisposeAsync();

        // Assert
        Directory.Exists(checkout.RootPath).ShouldBeFalse();
    }

    [Fact]
    public async Task GivenUnknownService_WhenFetch_ThenReturnsNotConfigured()
    {
        // Arrange
        var gitSourceCodeFetcher = CreateFetcherForLocalRepository(repositoryRef: null);

        // Act
        var outcome = await gitSourceCodeFetcher.FetchAsync("unknown", CancellationToken.None);

        // Assert
        outcome.AsT1.Code.ShouldBe(SourceCodeErrors.RepositoryNotConfiguredCode);
    }

    [Fact]
    public async Task GivenMissingRef_WhenFetch_ThenReturnsFetchFailed()
    {
        // Arrange
        var gitSourceCodeFetcher = CreateFetcherForLocalRepository(repositoryRef: "missing-branch");

        // Act
        var outcome = await gitSourceCodeFetcher.FetchAsync(Service, CancellationToken.None);

        // Assert
        outcome.AsT1.Code.ShouldBe(SourceCodeErrors.FetchFailedCode);
        Directory.GetFileSystemEntries(WorkingDirectory).ShouldBeEmpty();
    }

    #region Arrange

    private const string Service = "orders";
    private const string FileName = "Orders.cs";
    private const string FileContent = "public sealed class Orders;";
    private readonly DirectoryInfo _temporaryDirectory = Directory.CreateTempSubdirectory("alert-intake-git-");

    private string RepositoryDirectory
        => Path.Combine(_temporaryDirectory.FullName, "repository");

    private string WorkingDirectory
        => Path.Combine(_temporaryDirectory.FullName, "workspaces");

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(RepositoryDirectory);
        await File.WriteAllTextAsync(Path.Combine(RepositoryDirectory, FileName), FileContent).ConfigureAwait(false);
        await RunGitInRepositoryAsync("init", "--initial-branch", "main").ConfigureAwait(false);
        await RunGitInRepositoryAsync("add", ".").ConfigureAwait(false);
        await RunGitInRepositoryAsync("-c", "user.name=test", "-c", "user.email=test@test.invalid",
            "-c", "commit.gpgsign=false", "commit", "--message", "initial").ConfigureAwait(false);
    }

    public Task DisposeAsync()
    {
        foreach (var file in _temporaryDirectory.EnumerateFiles("*", SearchOption.AllDirectories))
        {
            file.Attributes = FileAttributes.Normal;
        }

        _temporaryDirectory.Delete(recursive: true);
        return Task.CompletedTask;
    }

    private GitSourceCodeFetcher CreateFetcherForLocalRepository(string? repositoryRef)
        => new(Options.Create(new SourceCodeOptions
        {
            WorkingDirectory = WorkingDirectory,
            Repositories = new Dictionary<string, RepositoryOptions>(StringComparer.Ordinal)
            {
                [Service] = new() { Url = new Uri(RepositoryDirectory).AbsoluteUri, Ref = repositoryRef }
            }
        }));

    private async Task RunGitInRepositoryAsync(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("git", arguments) { WorkingDirectory = RepositoryDirectory };
        using var process = Process.Start(startInfo)!;
        await process.WaitForExitAsync().ConfigureAwait(false);
        process.ExitCode.ShouldBe(0);
    }

    #endregion
}
