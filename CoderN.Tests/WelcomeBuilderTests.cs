namespace CoderN.Tests;

public sealed class WelcomeBuilderTests
{
    [Fact]
    public void Build_KeepsBoxShapeForLongPaths()
    {
        var workspace = new WorkspaceContext
        {
            Cwd = "/very/long/path/for/the/mini/agent/welcome/screen/that/should/truncate/cleanly",
            RepoRoot = "/very/long/path",
            Branch = "main",
            DefaultBranch = "main",
            Status = "clean",
            RecentCommits = [],
            ProjectDocs = new Dictionary<string, string>(),
        };

        var welcome = WelcomeBuilder.Build(workspace, "qwen3.5:4b", "ask", "20260401-144025-2dd0aa", 80);
        var lines = welcome.Split(Environment.NewLine);

        Assert.True(lines.Length >= 5);
        Assert.Single(lines.Select(line => line.Length).Distinct());
        Assert.Contains("...", welcome);
        Assert.Contains("O   O", welcome);
        Assert.DoesNotContain("MINI-CODING-AGENT", welcome);
        Assert.Contains("MINI CODING AGENT", welcome);
    }

    [Theory]
    [InlineData(40, 68)]
    [InlineData(80, 80)]
    [InlineData(120, 84)]
    public void Build_ClampsRenderedWidth(int requestedWidth, int expectedWidth)
    {
        var workspace = new WorkspaceContext
        {
            Cwd = "/tmp/project",
            RepoRoot = "/tmp/project",
            Branch = "main",
            DefaultBranch = "main",
            Status = "clean",
            RecentCommits = [],
            ProjectDocs = new Dictionary<string, string>(),
        };

        var welcome = WelcomeBuilder.Build(workspace, "qwen3.5:4b", "auto", "session-1", requestedWidth);
        var lines = welcome.Split(Environment.NewLine);

        Assert.All(lines, line => Assert.Equal(expectedWidth, line.Length));
    }

    [Fact]
    public void Build_IncludesApprovalModelAndSessionSummary()
    {
        var workspace = new WorkspaceContext
        {
            Cwd = "/tmp/project",
            RepoRoot = "/tmp/project",
            Branch = "feature/agent",
            DefaultBranch = "main",
            Status = "clean",
            RecentCommits = [],
            ProjectDocs = new Dictionary<string, string>(),
        };

        var welcome = WelcomeBuilder.Build(workspace, "qwen3.5:4b", "never", "session-abc", 80);

        Assert.Contains("MODEL", welcome);
        Assert.Contains("qwen3.5:4b", welcome);
        Assert.Contains("APPROVAL", welcome);
        Assert.Contains("never", welcome);
        Assert.Contains("BRANCH", welcome);
        Assert.Contains("feature/agent", welcome);
        Assert.Contains("SESSION", welcome);
        Assert.Contains("session-abc", welcome);
    }
}
