namespace CoderN.Tests;

public sealed class CoderNOptionsTests
{
    [Fact]
    public void Parse_ParsesCoreFlagsAndPrompt()
    {
        var options = CoderNOptions.Parse(
        [
            "--cwd", "tmp/mini-coding-agent",
            "--model", "qwen3.5:9b",
            "--host", "http://127.0.0.1:11434",
            "--resume", "latest",
            "--approval", "auto",
            "--max-steps", "9",
            "--max-output-tokens", "1024",
            "--temperature", "0.1",
            "--top-p", "0.8",
            "inspect",
            "repo",
        ]);

        Assert.Equal("tmp/mini-coding-agent", options.Cwd);
        Assert.Equal("qwen3.5:9b", options.Model);
        Assert.Equal("http://127.0.0.1:11434", options.Host);
        Assert.Equal("latest", options.Resume);
        Assert.Equal(ApprovalPolicy.Auto, options.Approval);
        Assert.Equal(9, options.MaxStepsHint);
        Assert.Equal(1024, options.MaxOutputTokens);
        Assert.Equal(0.1f, options.Temperature);
        Assert.Equal(0.8f, options.TopP);
        Assert.Equal("inspect repo", options.OneShotPrompt);
    }

    [Fact]
    public void Parse_ThrowsHelpRequested_ForHelpFlag()
    {
        Assert.Throws<HelpRequestedException>(() => CoderNOptions.Parse(["--help"]));
    }

    [Fact]
    public void Parse_ThrowsHelpRequested_ForShortHelpFlag()
    {
        Assert.Throws<HelpRequestedException>(() => CoderNOptions.Parse(["-h"]));
    }

    [Fact]
    public void Parse_ThrowsForInvalidApproval()
    {
        var exception = Assert.Throws<ArgumentException>(() => CoderNOptions.Parse(["--approval", "maybe"]));
        Assert.Contains("invalid approval mode", exception.Message);
    }

    [Fact]
    public void Parse_ThrowsForUnknownOption()
    {
        var exception = Assert.Throws<ArgumentException>(() => CoderNOptions.Parse(["--unknown"]));

        Assert.Contains("unknown option", exception.Message);
    }

    [Fact]
    public void Parse_ThrowsForUnknownShortOption()
    {
        var exception = Assert.Throws<ArgumentException>(() => CoderNOptions.Parse(["-x"]));

        Assert.Contains("unknown option: -x", exception.Message);
    }

    [Fact]
    public void Parse_ThrowsForMissingOptionValue()
    {
        var exception = Assert.Throws<ArgumentException>(() => CoderNOptions.Parse(["--model"]));

        Assert.Contains("missing value for --model", exception.Message);
    }

    [Fact]
    public void Parse_ThrowsWhenNextTokenIsAnotherFlag_InsteadOfValue()
    {
        var exception = Assert.Throws<ArgumentException>(() => CoderNOptions.Parse(["--model", "--host", "http://127.0.0.1:11434"]));

        Assert.Equal("missing value for --model", exception.Message);
    }

    [Fact]
    public void Parse_ParsesPromptWithoutFlags()
    {
        var options = CoderNOptions.Parse(["summarize", "this", "repo"]);

        Assert.Equal("summarize this repo", options.OneShotPrompt);
        Assert.Equal(".", options.Cwd);
        Assert.Equal(ApprovalPolicy.Ask, options.Approval);
        Assert.Equal("qwen3.5:9b", options.Model);
    }

    [Fact]
    public void Parse_TreatsTokensAfterDoubleDashAsPrompt()
    {
        var options = CoderNOptions.Parse(["--model", "qwen3.5:4b", "--", "-h", "--not-a-flag", "literal"]);

        Assert.Equal("qwen3.5:4b", options.Model);
        Assert.Equal("-h --not-a-flag literal", options.OneShotPrompt);
    }

    [Theory]
    [InlineData("--max-steps", "nope", "invalid integer for --max-steps: nope")]
    [InlineData("--max-output-tokens", "x", "invalid integer for --max-output-tokens: x")]
    [InlineData("--temperature", "hot", "invalid number for --temperature: hot")]
    [InlineData("--top-p", "wide", "invalid number for --top-p: wide")]
    public void Parse_ThrowsHelpfulMessage_ForInvalidNumericValue(string option, string value, string expectedMessage)
    {
        var exception = Assert.Throws<ArgumentException>(() => CoderNOptions.Parse([option, value]));

        Assert.Equal(expectedMessage, exception.Message);
    }

    [Theory]
    [InlineData("--ollama-timeout", "0", "--ollama-timeout must be >= 1")]
    [InlineData("--max-steps", "0", "--max-steps must be >= 1")]
    [InlineData("--max-output-tokens", "0", "--max-output-tokens must be >= 1")]
    [InlineData("--temperature", "-0.1", "--temperature must be >= 0")]
    [InlineData("--top-p", "-0.1", "--top-p must be in [0, 1]")]
    [InlineData("--top-p", "1.1", "--top-p must be in [0, 1]")]
    public void Parse_ThrowsHelpfulMessage_ForOutOfRangeNumericValue(string option, string value, string expectedMessage)
    {
        var exception = Assert.Throws<ArgumentException>(() => CoderNOptions.Parse([option, value]));

        Assert.Equal(expectedMessage, exception.Message);
    }

    [Fact]
    public void UsageText_IncludesAllSupportedFlags()
    {
        var usage = CoderNOptions.UsageText;

        Assert.Contains("--cwd PATH", usage);
        Assert.Contains("--model MODEL", usage);
        Assert.Contains("--host URL", usage);
        Assert.Contains("--ollama-timeout N", usage);
        Assert.Contains("--resume latest|ID", usage);
        Assert.Contains("--approval ask|auto|never", usage);
        Assert.Contains("--max-steps N", usage);
        Assert.Contains("--max-output-tokens N", usage);
        Assert.Contains("--temperature N", usage);
        Assert.Contains("--top-p N", usage);
        Assert.Contains("[prompt]", usage);
    }
}
