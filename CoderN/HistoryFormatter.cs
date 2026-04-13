using System.Text.Json;

namespace CoderN;

internal static class HistoryFormatter
{
    private const int MaxHistory = 12000;

    public static string Format(IReadOnlyList<SessionHistoryItem> history)
    {
        if (history.Count == 0)
        {
            return "- empty";
        }

        var lines = new List<string>();
        var seenReads = new HashSet<string>(StringComparer.Ordinal);
        var recentStart = Math.Max(0, history.Count - 6);

        for (var index = 0; index < history.Count; index++)
        {
            var item = history[index];
            var recent = index >= recentStart;

            if (item.Role == "tool" && item.Name is "write_file" or "patch_file")
            {
                var path = NormalizePath(GetPath(item.Args));
                if (!string.IsNullOrEmpty(path))
                {
                    seenReads.Remove(path);
                }
            }

            if (item.Role == "tool" && item.Name == "read_file" && !recent)
            {
                var path = NormalizePath(GetPath(item.Args));
                if (!string.IsNullOrEmpty(path))
                {
                    if (!seenReads.Add(path))
                    {
                        continue;
                    }
                }
            }

            if (item.Role == "tool")
            {
                var limit = recent ? 900 : 180;
                var argsJson = item.Args is JsonElement args ? JsonSerializer.Serialize(args) : "{}";
                lines.Add($"[tool:{item.Name}] {argsJson}");
                lines.Add(TextUtil.Clip(item.Content, limit));
            }
            else
            {
                var limit = recent ? 900 : 220;
                lines.Add($"[{item.Role}] {TextUtil.Clip(item.Content, limit)}");
            }
        }

        return TextUtil.Clip(string.Join(Environment.NewLine, lines), MaxHistory);
    }

    private static string? GetPath(JsonElement? args)
    {
        if (args is not JsonElement element || element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!element.TryGetProperty("path", out var pathElement) || pathElement.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return pathElement.GetString();
    }

    private static string? NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var normalized = path.Replace('\\', '/');
        while (normalized.StartsWith("./", StringComparison.Ordinal))
        {
            normalized = normalized[2..];
        }

        return normalized;
    }
}
