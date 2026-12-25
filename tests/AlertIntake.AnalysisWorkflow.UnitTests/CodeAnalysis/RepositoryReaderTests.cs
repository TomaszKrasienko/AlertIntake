using AlertIntake.AnalysisWorkflow.CodeAnalysis;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.CodeAnalysis;

public sealed class RepositoryReaderTests : IDisposable
{
    [Fact]
    public void GivenFile_WhenRead_ThenReturnsNumberedLines()
    {
        // Arrange
        CreateRepositoryFile("src/Orders.cs", "first\nsecond\nthird");

        // Act
        var result = _repositoryReader.Read("src/Orders.cs", startLine: 2, lineCount: 2);

        // Assert
        result.AsT0.ShouldBe("2: second\n3: third");
    }

    [Theory]
    [InlineData("../secret.txt")]
    [InlineData("/etc/passwd")]
    [InlineData(".git/config")]
    public void GivenForbiddenPath_WhenRead_ThenReturnsError(string path)
    {
        // Arrange
        CreateRepositoryFile(".git/config", "[core]");
        File.WriteAllText(Path.Combine(_temporaryDirectory.FullName, "secret.txt"), "secret");

        // Act
        var result = _repositoryReader.Read(path, startLine: 1, lineCount: 1);

        // Assert
        result.AsT1.Code.ShouldBe(CodeAnalysisErrors.PathForbiddenCode);
    }

    [Fact]
    public void GivenSymbolicLinkOutsideRoot_WhenRead_ThenReturnsError()
    {
        // Arrange
        var secretPath = Path.Combine(_temporaryDirectory.FullName, "secret.txt");
        File.WriteAllText(secretPath, "secret");
        File.CreateSymbolicLink(Path.Combine(RepositoryDirectory, "link.txt"), secretPath);

        // Act
        var result = _repositoryReader.Read("link.txt", startLine: 1, lineCount: 1);

        // Assert
        result.AsT1.Code.ShouldBe(CodeAnalysisErrors.PathForbiddenCode);
    }

    [Fact]
    public void GivenFileLongerThanLineLimit_WhenRead_ThenReturnsOnly400Lines()
    {
        // Arrange
        CreateRepositoryFile("Long.cs", string.Join('\n', Enumerable.Repeat("line", 401)));

        // Act
        var result = _repositoryReader.Read("Long.cs", startLine: 1, lineCount: 1000);

        // Assert
        result.AsT0.Split('\n').Length.ShouldBe(400);
    }

    [Fact]
    public void GivenText_WhenSearch_ThenReturnsPathLineAndContent()
    {
        // Arrange
        CreateRepositoryFile("src/Orders.cs", "public sealed class Orders\n{\n    private Order? _order;\n}");

        // Act
        var result = _repositoryReader.Search("ORDER?");

        // Assert
        result.AsT0.ShouldBe(["src/Orders.cs:3:     private Order? _order;"]);
    }

    [Fact]
    public void GivenMoreMatchesThanLimit_WhenSearch_ThenReturnsOnly100Matches()
    {
        // Arrange
        CreateRepositoryFile("Many.cs", string.Join('\n', Enumerable.Repeat("match", 101)));

        // Act
        var result = _repositoryReader.Search("match");

        // Assert
        result.AsT0.Count.ShouldBe(100);
    }

    [Fact]
    public void GivenBinaryFile_WhenSearch_ThenReturnsNoMatchFromIt()
    {
        // Arrange
        CreateRepositoryFile("app.dll", "match\0");

        // Act
        var result = _repositoryReader.Search("match");

        // Assert
        result.AsT0.ShouldBeEmpty();
    }

    [Fact]
    public void GivenFileOver1Megabyte_WhenSearch_ThenReturnsNoMatchFromIt()
    {
        // Arrange
        CreateRepositoryFile("huge.txt", "match" + new string('x', 1024 * 1024));

        // Act
        var result = _repositoryReader.Search("match");

        // Assert
        result.AsT0.ShouldBeEmpty();
    }

    [Fact]
    public void GivenFileAndDirectory_WhenList_ThenReturnsBothSortedWithDirectoryEndingInSlash()
    {
        // Arrange
        CreateRepositoryFile("src/Orders.cs", "content");
        CreateRepositoryFile("README.md", "readme");

        // Act
        var result = _repositoryReader.List(string.Empty);

        // Assert
        result.AsT0.ShouldBe(["README.md", "src/"]);
    }

    [Fact]
    public void GivenFiles_WhenList_ThenSkipsGitDirectory()
    {
        // Arrange
        CreateRepositoryFile(".git/config", "[core]");
        CreateRepositoryFile("README.md", "readme");

        // Act
        var result = _repositoryReader.List(string.Empty);

        // Assert
        result.AsT0.ShouldNotContain(entry => entry.StartsWith(".git", StringComparison.Ordinal));
    }

    [Fact]
    public void GivenMoreEntriesThanLimit_WhenList_ThenReturnsOnly200Entries()
    {
        // Arrange
        foreach (var number in Enumerable.Range(0, 201))
        {
            CreateRepositoryFile($"File{number}.cs", "content");
        }

        // Act
        var result = _repositoryReader.List(string.Empty);

        // Assert
        result.AsT0.Count.ShouldBe(200);
    }

    #region Arrange

    private readonly DirectoryInfo _temporaryDirectory = Directory.CreateTempSubdirectory("alert-intake-reader-");
    private readonly RepositoryReader _repositoryReader;

    public RepositoryReaderTests()
    {
        Directory.CreateDirectory(RepositoryDirectory);
        _repositoryReader = new RepositoryReader(RepositoryDirectory);
    }

    private string RepositoryDirectory
        => Path.Combine(_temporaryDirectory.FullName, "repository");

    private void CreateRepositoryFile(string relativePath, string content)
    {
        var path = Path.Combine(RepositoryDirectory, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    public void Dispose()
        => _temporaryDirectory.Delete(recursive: true);

    #endregion
}
