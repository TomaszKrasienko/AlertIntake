using System.Text.Json;
using AlertIntake.AnalysisWorkflow.CodeAnalysis;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.DTOs;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Mappers;
using AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;
using AlertIntake.AnalysisWorkflow.Diagnoses.DTOs;
using AlertIntake.Application.Incidents;
using Shouldly;

namespace AlertIntake.AnalysisWorkflow.UnitTests.CodeAnalysis;

public sealed class CodeAnalysisMappingExtensionsTests : IDisposable
{
    [Fact]
    public void GivenFoundAnswer_WhenToCodeAnalysis_ThenReturnsDescriptionAndLocations()
    {
        // Arrange
        var reply = CreateReply("Found", "  Null order  ", new CodeLocationAnswerDto(ExistingFile, 1, 2));

        // Act
        var result = reply.ToCodeAnalysis(_repositoryReader);

        // Assert
        var codeAnalysis = result.AsT0.ShouldNotBeNull();
        codeAnalysis.Description.ShouldBe("Null order");
        codeAnalysis.Locations.ShouldBe([new CodeLocation(ExistingFile, 1, 2)]);
    }

    [Fact]
    public void GivenNotFoundAnswer_WhenToCodeAnalysis_ThenReturnsNull()
    {
        // Arrange
        var reply = CreateReply("NotFound", description: null);

        // Act
        var result = reply.ToCodeAnalysis(_repositoryReader);

        // Assert
        result.AsT0.ShouldBeNull();
    }

    [Theory]
    [InlineData("The order is null.")]
    [InlineData("{ not json }")]
    public void GivenUnreadableAnswer_WhenToCodeAnalysis_ThenReturnsError(string text)
    {
        // Arrange
        var reply = new ModelReplyDto(text);

        // Act
        var result = reply.ToCodeAnalysis(_repositoryReader);

        // Assert
        result.AsT1.Code.ShouldBe(CodeAnalysisErrors.UnreadableAnswerCode);
    }

    [Fact]
    public void GivenOnlyUnknownFiles_WhenToCodeAnalysis_ThenReturnsError()
    {
        // Arrange
        var reply = CreateReply("Found", "Null order", new CodeLocationAnswerDto("Missing.cs", 1, 2));

        // Act
        var result = reply.ToCodeAnalysis(_repositoryReader);

        // Assert
        result.AsT1.Code.ShouldBe(CodeAnalysisErrors.UnreadableAnswerCode);
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(3, 2)]
    public void GivenInvalidLineRange_WhenToCodeAnalysis_ThenReturnsError(int startLine, int endLine)
    {
        // Arrange
        var reply = CreateReply("Found", "Null order", new CodeLocationAnswerDto(ExistingFile, startLine, endLine));

        // Act
        var result = reply.ToCodeAnalysis(_repositoryReader);

        // Assert
        result.AsT1.Code.ShouldBe(CodeAnalysisErrors.UnreadableAnswerCode);
    }

    [Fact]
    public void GivenTooLongDescription_WhenToCodeAnalysis_ThenReturnsDescriptionCutTo4000Characters()
    {
        // Arrange
        var reply = CreateReply("Found", new string('x', 5000), new CodeLocationAnswerDto(ExistingFile, 1, 2));

        // Act
        var result = reply.ToCodeAnalysis(_repositoryReader);

        // Assert
        result.AsT0.ShouldNotBeNull().Description.Length.ShouldBe(4000);
    }

    [Fact]
    public void GivenMoreThan20Files_WhenToCodeAnalysis_ThenReturnsOnly20Locations()
    {
        // Arrange
        var locations = Enumerable.Range(1, 21).Select(line => new CodeLocationAnswerDto(ExistingFile, line, line)).ToArray();
        var reply = CreateReply("Found", "Null order", locations);

        // Act
        var result = reply.ToCodeAnalysis(_repositoryReader);

        // Assert
        result.AsT0.ShouldNotBeNull().Locations.Count.ShouldBe(20);
    }

    #region Arrange

    private const string ExistingFile = "Orders.cs";

    private readonly DirectoryInfo _temporaryDirectory = Directory.CreateTempSubdirectory("alert-intake-answer-");
    private readonly RepositoryReader _repositoryReader;

    public CodeAnalysisMappingExtensionsTests()
    {
        File.WriteAllText(Path.Combine(_temporaryDirectory.FullName, ExistingFile), "public sealed class Orders;");
        _repositoryReader = new RepositoryReader(_temporaryDirectory.FullName);
    }

    private static ModelReplyDto CreateReply(string outcome, string? description, params CodeLocationAnswerDto[] files)
        => new(JsonSerializer.Serialize(new CodeAnalysisAnswerDto(outcome, description, files), JsonSerializerOptions.Web));

    public void Dispose()
        => _temporaryDirectory.Delete(recursive: true);

    #endregion
}
