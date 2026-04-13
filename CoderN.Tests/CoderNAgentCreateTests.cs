namespace CoderN.Tests;

public sealed class CoderNAgentCreateTests
{
    [Fact]
    public async Task CreateAsync_ThrowsFriendlyError_WhenResumeSessionIsMissing()
    {
        var workspace = Path.Combine(Path.GetTempPath(), "codern-create-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspace);

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            CoderNAgent.CreateAsync(new CoderNOptions
            {
                Cwd = workspace,
                Resume = "missing-session",
            }));

        Assert.Equal("session not found: missing-session", exception.Message);
    }

    [Fact]
    public async Task CreateAsync_ThrowsFriendlyError_WhenResumeSessionIsCorrupt()
    {
        var workspace = Path.Combine(Path.GetTempPath(), "codern-create-" + Guid.NewGuid().ToString("N"));
        var sessionsRoot = Path.Combine(workspace, ".codern", "sessions");
        Directory.CreateDirectory(sessionsRoot);
        await File.WriteAllTextAsync(Path.Combine(sessionsRoot, "broken.json"), "{ not json");

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            CoderNAgent.CreateAsync(new CoderNOptions
            {
                Cwd = workspace,
                Resume = "broken",
            }));

        Assert.Equal("session is invalid: broken", exception.Message);
    }
}
