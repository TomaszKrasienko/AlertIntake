namespace AlertIntake.Application.SourceCode;

/// <summary>A temporary copy of code; disposing it removes the copy.</summary>
public sealed class SourceCheckout(string rootPath, Func<ValueTask> release) : IAsyncDisposable
{
    public string RootPath { get; } = rootPath;

    public ValueTask DisposeAsync()
        => release();
}
