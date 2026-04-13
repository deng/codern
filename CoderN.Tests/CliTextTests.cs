namespace CoderN.Tests;

public sealed class CliTextTests
{
    [Fact]
    public void HelpText_ListsAllSupportedSlashCommands()
    {
        var help = CliText.HelpText();

        Assert.Contains("Commands:", help);
        Assert.Contains("/help", help);
        Assert.Contains("/history", help);
        Assert.Contains("/memory", help);
        Assert.Contains("/session", help);
        Assert.Contains("/reset", help);
        Assert.Contains("/exit", help);
        Assert.Contains("/quit", help);
    }
}
