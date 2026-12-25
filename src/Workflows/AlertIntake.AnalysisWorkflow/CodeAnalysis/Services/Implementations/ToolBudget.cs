using System.Text;

namespace AlertIntake.AnalysisWorkflow.CodeAnalysis.Services.Implementations;

/// <summary>Limits of one analysis: the number of tool calls and the bytes the tools may return.</summary>
public sealed class ToolBudget(int maxCalls, int maxBytes)
{
    private int _calls;
    private long _bytes;

    public bool Exhausted { get; private set; }

    public bool TryUseCall()
    {
        _calls++;
        Exhausted |= _calls > maxCalls;
        return !Exhausted;
    }

    public bool TryConsume(string output)
    {
        _bytes += Encoding.UTF8.GetByteCount(output);
        Exhausted |= _bytes > maxBytes;
        return !Exhausted;
    }
}
