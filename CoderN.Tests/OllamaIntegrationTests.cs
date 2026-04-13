using System.Text.Json;

namespace CoderN.Tests;

[Trait("Category", "OllamaE2E")]
public sealed class OllamaIntegrationTests
{
    [Fact]
    public async Task RealOllamaAgentRun_PersistsSessionAndRecordsToolHistory()
    {
        var host = Environment.GetEnvironmentVariable("CODERN_E2E_OLLAMA_HOST");
        var model = Environment.GetEnvironmentVariable("CODERN_E2E_OLLAMA_MODEL");

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(model))
        {
            return;
        }

        var workspace = Path.Combine(Path.GetTempPath(), "codern-ollama-e2e-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspace);
        await File.WriteAllTextAsync(Path.Combine(workspace, "README.md"), "integration test workspace");
        await File.WriteAllTextAsync(Path.Combine(workspace, "sample.txt"), "hello");

        await using var agent = await CoderNAgent.CreateAsync(new CoderNOptions
        {
            Cwd = workspace,
            Host = host,
            Model = model,
            Approval = ApprovalPolicy.Never,
            MaxStepsHint = 3,
            OllamaTimeoutSeconds = 90,
            MaxOutputTokens = 256,
        });

        var response = await agent.AskAsync("Use the list_files tool on '.' and then summarize what you found in one short sentence.");

        Assert.False(string.IsNullOrWhiteSpace(response));
        Assert.True(File.Exists(agent.SessionPath));

        await using var stream = File.OpenRead(agent.SessionPath);
        var session = await JsonSerializer.DeserializeAsync<PersistedSession>(stream);
        Assert.NotNull(session);
        Assert.Contains(session!.History, item => item.Role == "user");
        Assert.Contains(session.History, item => item.Role == "assistant");
        Assert.Contains(session.History, item => item.Role == "tool");
    }
}
