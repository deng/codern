namespace CoderN.Tests;

public sealed class WorkspaceContextTests
{
    [Fact]
    public async Task BuildAsync_FallsBackToCwd_WhenDirectoryIsNotAGitRepo()
    {
        var root = CreateWorkspace();
        var readmePath = Path.Combine(root, "README.md");
        await File.WriteAllTextAsync(readmePath, "hello from readme");

        var context = await WorkspaceContext.BuildAsync(root);

        Assert.Equal(CanonicalizePath(root), CanonicalizePath(context.Cwd));
        Assert.Equal(CanonicalizePath(root), CanonicalizePath(context.RepoRoot));
        Assert.Equal("-", context.Branch);
        Assert.Equal("main", context.DefaultBranch);
        Assert.Equal("clean", context.Status);
        Assert.Contains("README.md", context.ProjectDocs.Keys);
        Assert.Contains("hello from readme", context.ProjectDocs["README.md"]);
    }

    [Fact]
    public async Task BuildAsync_CollectsDocsFromRepoRootAndNestedCwd()
    {
        var repoRoot = CreateWorkspace();
        InitializeGitRepo(repoRoot);
        var nested = Path.Combine(repoRoot, "src", "app");
        Directory.CreateDirectory(nested);

        await File.WriteAllTextAsync(Path.Combine(repoRoot, "README.md"), "root readme");
        await File.WriteAllTextAsync(Path.Combine(nested, "pyproject.toml"), "[project]\nname = \"nested\"");

        var context = await WorkspaceContext.BuildAsync(nested);

        Assert.Equal(CanonicalizePath(nested), CanonicalizePath(context.Cwd));
        Assert.Equal(CanonicalizePath(repoRoot), CanonicalizePath(context.RepoRoot));
        Assert.Contains("README.md", context.ProjectDocs.Keys);
        Assert.Contains("src/app/pyproject.toml", context.ProjectDocs.Keys);
        Assert.Contains("root readme", context.ProjectDocs["README.md"]);
        Assert.Contains("name = \"nested\"", context.ProjectDocs["src/app/pyproject.toml"]);
    }

    [Fact]
    public async Task BuildAsync_SkipsUnreadableProjectDocs()
    {
        var root = CreateWorkspace();
        var badReadme = Path.Combine(root, "README.md");

        try
        {
            File.CreateSymbolicLink(badReadme, Path.Combine(root, "missing-readme-target"));
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or PlatformNotSupportedException or IOException)
        {
            return;
        }

        var context = await WorkspaceContext.BuildAsync(root);

        Assert.DoesNotContain("README.md", context.ProjectDocs.Keys);
    }

    [Fact]
    public void ToPromptText_IncludesWorkspaceSummarySections()
    {
        var context = new WorkspaceContext
        {
            Cwd = "/tmp/project/src",
            RepoRoot = "/tmp/project",
            Branch = "feature/test",
            DefaultBranch = "main",
            Status = "M README.md",
            RecentCommits = ["abc123 first commit"],
            ProjectDocs = new Dictionary<string, string>
            {
                ["README.md"] = "hello world",
            },
        };

        var text = context.ToPromptText();

        Assert.Contains("Workspace:", text);
        Assert.Contains("- cwd: /tmp/project/src", text);
        Assert.Contains("- repo_root: /tmp/project", text);
        Assert.Contains("- branch: feature/test", text);
        Assert.Contains("- default_branch: main", text);
        Assert.Contains("- status:", text);
        Assert.Contains("M README.md", text);
        Assert.Contains("- recent_commits:", text);
        Assert.Contains("- abc123 first commit", text);
        Assert.Contains("- project_docs:", text);
        Assert.Contains("- README.md", text);
        Assert.Contains("hello world", text);
    }

    [Fact]
    public void ToPromptText_OrdersProjectDocsDeterministically()
    {
        var context = new WorkspaceContext
        {
            Cwd = "/tmp/project",
            RepoRoot = "/tmp/project",
            Branch = "main",
            DefaultBranch = "main",
            Status = "clean",
            RecentCommits = [],
            ProjectDocs = new Dictionary<string, string>
            {
                ["z-last.md"] = "z",
                ["A-first.md"] = "a",
                ["m-middle.md"] = "m",
            },
        };

        var text = context.ToPromptText();
        var firstIndex = text.IndexOf("- A-first.md", StringComparison.Ordinal);
        var middleIndex = text.IndexOf("- m-middle.md", StringComparison.Ordinal);
        var lastIndex = text.IndexOf("- z-last.md", StringComparison.Ordinal);

        Assert.True(firstIndex < middleIndex);
        Assert.True(middleIndex < lastIndex);
    }

    [Fact]
    public void ToPromptText_UsesSingleBulletForEmptyRecentCommits()
    {
        var context = new WorkspaceContext
        {
            Cwd = "/tmp/project",
            RepoRoot = "/tmp/project",
            Branch = "main",
            DefaultBranch = "main",
            Status = "clean",
            RecentCommits = [],
            ProjectDocs = new Dictionary<string, string>(),
        };

        var text = context.ToPromptText();

        Assert.Contains("- recent_commits:", text);
        Assert.Contains("- none", text);
        Assert.DoesNotContain("- - none", text);
    }

    private static string CreateWorkspace()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-workspace-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    private static void InitializeGitRepo(string root)
    {
        using var process = new System.Diagnostics.Process();
        process.StartInfo = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "git",
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        process.StartInfo.ArgumentList.Add("init");
        process.StartInfo.ArgumentList.Add("-q");
        process.Start();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException("git init failed for WorkspaceContext test");
        }
    }

    private static string CanonicalizePath(string path)
    {
        using var process = new System.Diagnostics.Process();
        process.StartInfo = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "/bin/zsh",
            WorkingDirectory = "/",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        process.StartInfo.ArgumentList.Add("-lc");
        process.StartInfo.ArgumentList.Add($"cd {Quote(path)} && pwd -P");
        process.Start();
        var stdout = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException("failed to canonicalize path for WorkspaceContext test");
        }

        return stdout.Trim();
    }

    private static string Quote(string text) => "'" + text.Replace("'", "'\"'\"'", StringComparison.Ordinal) + "'";
}
