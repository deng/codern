namespace CoderN.Tests;

public sealed class CoderNAgentDelegateOptionsTests
{
    [Fact]
    public void CreateDelegateOptions_MakesReadOnlyEphemeralChild()
    {
        var parent = new CoderNOptions
        {
            Cwd = "/tmp/workspace",
            Model = "qwen3.5:4b",
            Host = "http://127.0.0.1:11434",
            OllamaTimeoutSeconds = 300,
            Approval = ApprovalPolicy.Auto,
            MaxStepsHint = 6,
            MaxOutputTokens = 512,
            Temperature = 0.2f,
            TopP = 0.9f,
            Depth = 0,
            MaxDepth = 2,
        };

        var child = CoderNAgent.CreateDelegateOptions(parent, 3);

        Assert.Equal(parent.Cwd, child.Cwd);
        Assert.Equal(parent.Model, child.Model);
        Assert.Equal(parent.Host, child.Host);
        Assert.Equal(ApprovalPolicy.Never, child.Approval);
        Assert.True(child.ReadOnly);
        Assert.False(child.PersistSession);
        Assert.Equal(1, child.Depth);
        Assert.Equal(parent.MaxDepth, child.MaxDepth);
        Assert.Equal(3, child.MaxStepsHint);
    }

    [Fact]
    public void CreateDelegateOptions_ClampsMaxStepsAgainstParentBudget()
    {
        var parent = new CoderNOptions
        {
            MaxStepsHint = 2,
            Depth = 1,
            MaxDepth = 3,
        };

        var child = CoderNAgent.CreateDelegateOptions(parent, 99);

        Assert.Equal(1, child.MaxStepsHint);
        Assert.Equal(2, child.Depth);
    }
}
