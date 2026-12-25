using AlertIntake.Infrastructure.SourceCode;
using AlertIntake.Infrastructure.SourceCode.Validators;
using FluentValidation.TestHelper;

namespace AlertIntake.Infrastructure.UnitTests.SourceCode;

public sealed class SourceCodeOptionsValidatorTests
{
    [Fact]
    public void GivenHttpsRepository_WhenValidate_ThenHasNoErrors()
    {
        // Arrange
        var options = CreateOptionsWithRepository(new RepositoryOptions
        {
            Url = RepositoryUrl,
            Ref = "release/1.0",
            Subdirectory = "src/Orders"
        });

        // Act
        var result = _sourceCodeOptionsValidator.TestValidate(options);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void GivenNoRepositories_WhenValidate_ThenHasNoErrors()
    {
        // Arrange
        var options = new SourceCodeOptions { WorkingDirectory = WorkingDirectory };

        // Act
        var result = _sourceCodeOptionsValidator.TestValidate(options);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void GivenMissingWorkingDirectory_WhenValidate_ThenReturnsError()
    {
        // Arrange
        var options = new SourceCodeOptions { WorkingDirectory = string.Empty };

        // Act
        var result = _sourceCodeOptionsValidator.TestValidate(options);

        // Assert
        result.ShouldHaveValidationErrorFor(value => value.WorkingDirectory)
            .WithErrorCode(SourceCodeOptionsErrors.WorkingDirectoryRequiredCode);
    }

    [Theory]
    [InlineData("ssh://host/repo.git")]
    [InlineData("not-a-url")]
    [InlineData("/srv/repositories/orders")]
    [InlineData("https://user:password@host/repo.git")]
    public void GivenUnsupportedUrl_WhenValidate_ThenReturnsError(string url)
    {
        // Arrange
        var options = CreateOptionsWithRepository(new RepositoryOptions { Url = url });

        // Act
        var result = _sourceCodeOptionsValidator.TestValidate(options);

        // Assert
        result.ShouldHaveValidationErrors().WithErrorCode(SourceCodeOptionsErrors.UrlInvalidCode);
    }

    [Fact]
    public void GivenRefStartingWithDash_WhenValidate_ThenReturnsError()
    {
        // Arrange
        var options = CreateOptionsWithRepository(new RepositoryOptions { Url = RepositoryUrl, Ref = "--upload-pack=x" });

        // Act
        var result = _sourceCodeOptionsValidator.TestValidate(options);

        // Assert
        result.ShouldHaveValidationErrors().WithErrorCode(SourceCodeOptionsErrors.RefInvalidCode);
    }

    [Theory]
    [InlineData("../other")]
    [InlineData("/etc")]
    public void GivenSubdirectoryOutsideRepository_WhenValidate_ThenReturnsError(string subdirectory)
    {
        // Arrange
        var options = CreateOptionsWithRepository(new RepositoryOptions { Url = RepositoryUrl, Subdirectory = subdirectory });

        // Act
        var result = _sourceCodeOptionsValidator.TestValidate(options);

        // Assert
        result.ShouldHaveValidationErrors().WithErrorCode(SourceCodeOptionsErrors.SubdirectoryInvalidCode);
    }

    #region Arrange

    private const string WorkingDirectory = "workspaces";
    private const string RepositoryUrl = "https://git.test/shop/orders.git";
    private readonly SourceCodeOptionsValidator _sourceCodeOptionsValidator = new();

    private static SourceCodeOptions CreateOptionsWithRepository(RepositoryOptions repository)
        => new()
        {
            WorkingDirectory = WorkingDirectory,
            Repositories = new Dictionary<string, RepositoryOptions>(StringComparer.Ordinal) { ["orders"] = repository }
        };

    #endregion
}
