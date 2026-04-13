using System.Text.Json;

namespace CoderN;

internal sealed class ToolCallGuard
{
    private readonly Queue<string> _recentToolCalls = new();
    private readonly object _gate = new();
    private int _toolStepsThisRequest;

    public void Reset()
    {
        lock (_gate)
        {
            _toolStepsThisRequest = 0;
            _recentToolCalls.Clear();
        }
    }

    public bool TryBegin(int maxSteps, string name, object args, out string? error)
    {
        lock (_gate)
        {
            if (_toolStepsThisRequest >= maxSteps)
            {
                error = "error: step limit reached for this request; return a final answer";
                return false;
            }

            _toolStepsThisRequest++;

            var fingerprint = $"{name}:{JsonSerializer.Serialize(args)}";
            if (_recentToolCalls.Count >= 2 && _recentToolCalls.All(item => item == fingerprint))
            {
                error = $"error: repeated identical tool call for {name}; choose a different tool or return a final answer";
                return false;
            }

            _recentToolCalls.Enqueue(fingerprint);
            while (_recentToolCalls.Count > 2)
            {
                _recentToolCalls.Dequeue();
            }
        }

        error = null;
        return true;
    }
}
