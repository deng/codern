namespace CoderN.Tests;

public sealed class ReplCommandParserTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_ReturnsEmpty_ForBlankInput(string input)
    {
        var command = ReplCommandParser.Parse(input);

        Assert.Equal(ReplCommandKind.Empty, command.Kind);
        Assert.Null(command.Prompt);
    }

    [Theory]
    [InlineData("/exit")]
    [InlineData("/quit")]
    public void Parse_MapsExitAliases(string input)
    {
        var command = ReplCommandParser.Parse(input);

        Assert.Equal(ReplCommandKind.Exit, command.Kind);
    }

    [Theory]
    [InlineData("/help", nameof(ReplCommandKind.Help))]
    [InlineData("/memory", nameof(ReplCommandKind.Memory))]
    [InlineData("/history", nameof(ReplCommandKind.History))]
    [InlineData("/session", nameof(ReplCommandKind.Session))]
    [InlineData("/reset", nameof(ReplCommandKind.Reset))]
    public void Parse_MapsKnownSlashCommands(string input, string expected)
    {
        var command = ReplCommandParser.Parse(input);

        Assert.Equal(expected, command.Kind.ToString());
        Assert.Null(command.Prompt);
    }

    [Theory]
    [InlineData("inspect repo")]
    [InlineData("  inspect repo  ")]
    [InlineData("/unknown")]
    public void Parse_TreatsNonMappedInputAsPrompt(string input)
    {
        var command = ReplCommandParser.Parse(input);

        Assert.Equal(ReplCommandKind.Prompt, command.Kind);
        Assert.Equal(input.Trim(), command.Prompt);
    }
}
