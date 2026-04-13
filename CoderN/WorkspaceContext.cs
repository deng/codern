using System.Text;

namespace CoderN;

public sealed class WorkspaceContext
{
    private static readonly string[] DocNames = ["AGENTS.md", "README.md", "pyproject.toml", "package.json", "*.csproj"];

    public required string Cwd { get; init; }
    public required string RepoRoot { get; init; }
    public required string Branch { get; init; }
    public required string DefaultBranch { get; init; }
    public required string Status { get; init; }
    public required IReadOnlyList<string> RecentCommits { get; init; }
    public required IReadOnlyDictionary<string, string> ProjectDocs { get; init; }

    public static async Task<WorkspaceContext> BuildAsync(string cwd, CancellationToken cancellationToken = default)
    {
        var resolvedCwd = await CanonicalizeDirectoryAsync(cwd, cancellationToken);

        async Task<string> GitAsync(string[] args, string fallback = "")
        {
            try
            {
                var result = await ProcessRunner.RunAsync("git", args, resolvedCwd, TimeSpan.FromSeconds(5), cancellationToken);
                return result.ExitCode == 0 ? result.Stdout.Trim() : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        var repoRoot = await GitAsync(["rev-parse", "--show-toplevel"], resolvedCwd);
        repoRoot = await CanonicalizeDirectoryAsync(string.IsNullOrWhiteSpace(repoRoot) ? resolvedCwd : repoRoot, cancellationToken);

        var docs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var basePath in new[] { repoRoot, resolvedCwd })
        {
            foreach (var pattern in DocNames.OrderBy(pattern => pattern, StringComparer.OrdinalIgnoreCase))
            {
                IEnumerable<string> paths;
                try
                {
                    paths = Directory.EnumerateFiles(basePath, pattern, SearchOption.TopDirectoryOnly)
                        .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                        .ToArray();
                }
                catch
                {
                    continue;
                }

                foreach (var path in paths)
                {
                    var relative = Path.GetRelativePath(repoRoot, path).Replace('\\', '/');
                    if (docs.ContainsKey(relative))
                    {
                        continue;
                    }

                    try
                    {
                        docs[relative] = TextUtil.Clip(await File.ReadAllTextAsync(path, cancellationToken), 1200);
                    }
                    catch
                    {
                    }
                }
            }
        }

        return new WorkspaceContext
        {
            Cwd = resolvedCwd,
            RepoRoot = repoRoot,
            Branch = await GitAsync(["branch", "--show-current"], "-"),
            DefaultBranch = (await GitAsync(["symbolic-ref", "--short", "refs/remotes/origin/HEAD"], "origin/main")).Replace("origin/", string.Empty, StringComparison.Ordinal),
            Status = TextUtil.Clip(await GitAsync(["status", "--short"], "clean"), 1500),
            RecentCommits = (await GitAsync(["log", "--oneline", "-5"])).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            ProjectDocs = docs,
        };
    }

    public string ToPromptText()
    {
        var builder = new StringBuilder();
        builder.AppendLine("Workspace:");
        builder.AppendLine($"- cwd: {Cwd}");
        builder.AppendLine($"- repo_root: {RepoRoot}");
        builder.AppendLine($"- branch: {Branch}");
        builder.AppendLine($"- default_branch: {DefaultBranch}");
        builder.AppendLine("- status:");
        builder.AppendLine(Status.Length == 0 ? "clean" : Status);
        builder.AppendLine("- recent_commits:");
        foreach (var commit in RecentCommits.DefaultIfEmpty("none"))
        {
            builder.AppendLine($"- {commit}");
        }

        builder.AppendLine("- project_docs:");
        if (ProjectDocs.Count == 0)
        {
            builder.AppendLine("- none");
        }
        else
        {
            foreach (var pair in ProjectDocs.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
            {
                builder.AppendLine($"- {pair.Key}");
                builder.AppendLine(pair.Value);
            }
        }

        return builder.ToString().TrimEnd();
    }

    private static async Task<string> CanonicalizeDirectoryAsync(string path, CancellationToken cancellationToken)
    {
        var fullPath = Path.GetFullPath(path);
        if (!Directory.Exists(fullPath))
        {
            return fullPath;
        }

        try
        {
            var command = $"cd {Quote(fullPath)} && pwd -P";
            var result = await ProcessRunner.RunShellAsync(command, "/", TimeSpan.FromSeconds(5), cancellationToken);
            if (result.ExitCode == 0 && !string.IsNullOrWhiteSpace(result.Stdout))
            {
                return result.Stdout.Trim();
            }
        }
        catch
        {
        }

        return fullPath;
    }

    private static string Quote(string text) => "'" + text.Replace("'", "'\"'\"'", StringComparison.Ordinal) + "'";
}
