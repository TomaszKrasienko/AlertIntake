using System.Text;
using AlertIntake.Infrastructure.SourceCode;
using AlertIntake.Infrastructure.SourceCode.Mappers;
using Shouldly;

namespace AlertIntake.Infrastructure.UnitTests.SourceCode;

public sealed class GitCommandMappingExtensionsTests
{
    [Fact]
    public void GivenRepository_WhenToCloneCommand_ThenReturnsShallowCloneArgumentsWithSymlinksDisabled()
    {
        // Arrange
        var repository = new RepositoryOptions { Url = RepositoryUrl };

        // Act
        var command = repository.ToCloneCommand(Directory);

        // Assert
        command.Arguments.ShouldBe(["clone", "--depth", "1", "-c", "core.symlinks=false", "--", RepositoryUrl, Directory]);
    }

    [Fact]
    public void GivenRepository_WhenToCloneCommand_ThenReturnsGitTerminalPromptEnvironmentValueAsZero()
    {
        // Arrange
        var repository = new RepositoryOptions { Url = RepositoryUrl };

        // Act
        var command = repository.ToCloneCommand(Directory);

        // Assert
        command.Environment["GIT_TERMINAL_PROMPT"].ShouldBe("0");
    }

    [Fact]
    public void GivenRef_WhenToCloneCommand_ThenAddsBranchArgument()
    {
        // Arrange
        var repository = new RepositoryOptions { Url = RepositoryUrl, Ref = "release/1.0" };

        // Act
        var command = repository.ToCloneCommand(Directory);

        // Assert
        command.Arguments.ShouldBe(
            ["clone", "--depth", "1", "-c", "core.symlinks=false", "--branch", "release/1.0", "--", RepositoryUrl, Directory]);
    }

    [Fact]
    public void GivenNoRef_WhenToCloneCommand_ThenHasNoBranchArgument()
    {
        // Arrange
        var repository = new RepositoryOptions { Url = RepositoryUrl, Ref = null };

        // Act
        var command = repository.ToCloneCommand(Directory);

        // Assert
        command.Arguments.ShouldNotContain(argument => string.Equals(argument, "--branch", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenAccessToken_WhenToCloneCommand_ThenReturnsTokenOnlyInEnvironmentAsAuthorizationHeader()
    {
        // Arrange
        var repository = new RepositoryOptions { Url = RepositoryUrl, AccessToken = "secret-token" };
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes("x-access-token:secret-token"));

        // Act
        var command = repository.ToCloneCommand(Directory);

        // Assert
        command.Arguments.ShouldNotContain(argument => argument.Contains("secret-token", StringComparison.Ordinal) || argument.Contains(credentials, StringComparison.Ordinal));
        command.Environment["GIT_CONFIG_COUNT"].ShouldBe("1");
        command.Environment["GIT_CONFIG_KEY_0"].ShouldBe("http.extraHeader");
        command.Environment["GIT_CONFIG_VALUE_0"].ShouldBe($"Authorization: Basic {credentials}");
    }

    #region Arrange

    private const string RepositoryUrl = "https://git.test/shop/orders.git";
    private const string Directory = "checkout";

    #endregion
}
