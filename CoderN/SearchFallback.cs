namespace CoderN;

internal static class SearchFallback
{
    public static async Task<(string Output, string? Error)> FormatMatchesAsync(
        string pattern,
        string repoRoot,
        IEnumerable<string> files,
        Func<string, Task<(string[]? Lines, string? Error)>> readLines,
        int maxMatches = 200)
    {
        var comparison = UseCaseSensitiveMatch(pattern)
            ? StringComparison.Ordinal
            : StringComparison.OrdinalIgnoreCase;

        var matches = new List<string>();
        foreach (var file in files
                     .OrderBy(file => Path.GetRelativePath(repoRoot, file).Replace('\\', '/'), StringComparer.OrdinalIgnoreCase))
        {
            var (lines, error) = await readLines(file);
            if (error is not null)
            {
                return (string.Empty, error);
            }

            if (lines is null)
            {
                continue;
            }

            for (var index = 0; index < lines.Length; index++)
            {
                if (!lines[index].Contains(pattern, comparison))
                {
                    continue;
                }

                var relative = Path.GetRelativePath(repoRoot, file).Replace('\\', '/');
                matches.Add($"{relative}:{index + 1}:{lines[index]}");
                if (matches.Count >= maxMatches)
                {
                    return (string.Join(Environment.NewLine, matches), null);
                }
            }
        }

        return (matches.Count == 0 ? "(no matches)" : string.Join(Environment.NewLine, matches), null);
    }

    private static bool UseCaseSensitiveMatch(string pattern) =>
        pattern.Any(char.IsUpper);
}
