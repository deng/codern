namespace CoderN.Tests;

public sealed class MemoryFormatterTests
{
    [Fact]
    public void Format_ShowsEmptyMarkers_WhenMemoryIsBlank()
    {
        var text = MemoryFormatter.Format(new SessionMemory());

        Assert.Equal(
            "Memory:\n- task: -\n- files: -\n- notes:\n- none",
            text.Replace("\r", string.Empty, StringComparison.Ordinal));
    }

    [Fact]
    public void Format_ShowsTaskFilesAndNotes_WhenPresent()
    {
        var memory = new SessionMemory
        {
            Task = "inspect repo",
            Files = ["README.md", "src/App.cs"],
            Notes = ["checked layout", "tests pass"],
        };

        var text = MemoryFormatter.Format(memory);

        Assert.Contains("- task: inspect repo", text);
        Assert.Contains("- files: README.md, src/App.cs", text);
        Assert.Contains("- notes:", text);
        Assert.Contains("- checked layout", text);
        Assert.Contains("- tests pass", text);
    }
}
