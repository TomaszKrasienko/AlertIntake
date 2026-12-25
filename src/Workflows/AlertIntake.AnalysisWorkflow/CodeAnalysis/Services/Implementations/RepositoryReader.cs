using System.Globalization;
using System.Text;
using AlertIntake.Application.Common;
using OneOf;

namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;

/// <summary>
/// Read-only access to the files under one directory. Paths come from the model, so they are untrusted:
/// nothing outside of the directory, in <c>.git</c> or behind a link is reachable.
/// </summary>
public sealed class RepositoryReader(string rootPath)
{
    private const int MaxEntries = 200;
    private const int MaxMatches = 100;
    private const int MaxLines = 400;
    private const long MaxSearchedFileBytes = 1024 * 1024;
    private const string GitDirectory = ".git";
    private const string ParentSegment = "..";
    private const char PathSeparator = '/';

    private readonly string _rootPath = Path.GetFullPath(rootPath);

    public OneOf<IReadOnlyList<string>, ErrorDto> List(string directory)
    {
        var fullPath = Resolve(directory);
        if (fullPath is null)
        {
            return PathForbidden();
        }

        if (!Directory.Exists(fullPath))
        {
            return PathNotFound();
        }

        return Entries(new DirectoryInfo(fullPath))
            .Select(entry => entry is DirectoryInfo ? $"{ToRelativePath(entry)}{PathSeparator}" : ToRelativePath(entry))
            .Take(MaxEntries)
            .ToArray();
    }

    /// <summary>Plain case-insensitive text search; no regular expressions.</summary>
    public OneOf<IReadOnlyList<string>, ErrorDto> Search(string text)
        => Files(new DirectoryInfo(_rootPath))
            .SelectMany(file => Matches(file, text))
            .Take(MaxMatches)
            .ToArray();

    public OneOf<string, ErrorDto> Read(string path, int startLine, int lineCount)
    {
        var fullPath = Resolve(path);
        if (fullPath is null)
        {
            return PathForbidden();
        }

        if (!File.Exists(fullPath))
        {
            return PathNotFound();
        }

        var firstLine = Math.Max(startLine, 1);
        var lines = File.ReadLines(fullPath)
            .Skip(firstLine - 1)
            .Take(Math.Clamp(lineCount, 1, MaxLines))
            .Select((line, index) => string.Create(CultureInfo.InvariantCulture, $"{firstLine + index}: {line}"));

        return string.Join('\n', lines);
    }

    public bool Contains(string path)
        => Resolve(path) is { } fullPath && File.Exists(fullPath);

    private string? Resolve(string path)
    {
        if (Path.IsPathRooted(path))
        {
            return null;
        }

        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, path));
        var segments = Path.GetRelativePath(_rootPath, fullPath)
            .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var current = _rootPath;
        foreach (var segment in segments)
        {
            current = Path.Combine(current, segment);
            if (string.Equals(segment, ParentSegment, StringComparison.Ordinal)
                || string.Equals(segment, GitDirectory, StringComparison.OrdinalIgnoreCase)
                || new FileInfo(current).LinkTarget is not null)
            {
                return null;
            }
        }

        return fullPath;
    }

    private static IEnumerable<FileSystemInfo> Entries(DirectoryInfo directory)
        => directory
            .EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = FileAttributes.ReparsePoint })
            .Where(entry => !string.Equals(entry.Name, GitDirectory, StringComparison.OrdinalIgnoreCase))
            .OrderBy(entry => entry.Name, StringComparer.Ordinal);

    private static IEnumerable<FileInfo> Files(DirectoryInfo directory)
        => Entries(directory).SelectMany(entry => entry is DirectoryInfo child ? Files(child) : [(FileInfo)entry]);

    private IEnumerable<string> Matches(FileInfo file, string text)
    {
        if (file.Length > MaxSearchedFileBytes)
        {
            return [];
        }

        var content = File.ReadAllText(file.FullName, Encoding.UTF8);
        if (content.Contains('\0', StringComparison.Ordinal))
        {
            return [];
        }

        var relativePath = ToRelativePath(file);
        return content.Split('\n')
            .Select((line, index) => (Line: line.TrimEnd('\r'), Number: index + 1))
            .Where(match => match.Line.Contains(text, StringComparison.OrdinalIgnoreCase))
            .Select(match => string.Create(CultureInfo.InvariantCulture, $"{relativePath}:{match.Number}: {match.Line}"));
    }

    private string ToRelativePath(FileSystemInfo entry)
        => Path.GetRelativePath(_rootPath, entry.FullName).Replace(Path.DirectorySeparatorChar, PathSeparator);

    private static ErrorDto PathForbidden()
        => Error(CodeAnalysisErrors.PathForbiddenCode, CodeAnalysisErrors.PathForbiddenMessage);

    private static ErrorDto PathNotFound()
        => Error(CodeAnalysisErrors.PathNotFoundCode, CodeAnalysisErrors.PathNotFoundMessage);

    private static ErrorDto Error(string code, string message)
        => new(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal));
}
