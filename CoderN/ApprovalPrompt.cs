using System.Text.Json;

namespace CoderN;

internal static class ApprovalPrompt
{
    public static string Build(string toolName, IReadOnlyDictionary<string, object?> args)
    {
        return $"approve {toolName} {JsonSerializer.Serialize(args)}? [y/N] ";
    }

    public static bool IsApproved(string? answer)
    {
        var normalized = answer?.Trim();
        return string.Equals(normalized, "y", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "yes", StringComparison.OrdinalIgnoreCase);
    }
}
