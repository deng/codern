using System.Text.Json;

namespace CoderN.Tests;

public sealed class HistoryFormatterTests
{
    [Fact]
    public void Format_ReturnsEmptyMarker_WhenHistoryIsEmpty()
    {
        var result = HistoryFormatter.Format([]);

        Assert.Equal("- empty", result);
    }

    [Fact]
    public void Format_DeduplicatesRepeatedReads_WithoutWriteBetweenThem()
    {
        var history = new List<SessionHistoryItem>
        {
            User("check logs", "0"),
            Assistant("tool call", "1"),
            Tool("read_file", new { path = "log.txt" }, "# log.txt\n   1: stable\n", "2"),
            Assistant("tool call", "3"),
            Tool("list_files", new { }, string.Empty, "4"),
            Tool("list_files", new { }, string.Empty, "5"),
            Tool("list_files", new { }, string.Empty, "6"),
            Tool("list_files", new { }, string.Empty, "7"),
            Tool("list_files", new { }, string.Empty, "8"),
            Tool("list_files", new { }, string.Empty, "9"),
        };

        history.Insert(3, Tool("read_file", new { path = "log.txt" }, "# log.txt\n   1: stable\n", "3b"));

        var result = HistoryFormatter.Format(history);

        Assert.Equal(1, CountOccurrences(result, "stable"));
    }

    [Fact]
    public void Format_KeepsReadAfterWrite_OnSamePath()
    {
        var history = new List<SessionHistoryItem>
        {
            User("update config", "0"),
            Assistant("tool call", "1"),
            Tool("read_file", new { path = "config.txt" }, "# config.txt\n   1: setting=true\n", "2"),
            Assistant("tool call", "3"),
            Tool("write_file", new { path = "config.txt", content = "setting=false\n" }, "wrote config.txt", "4"),
            Assistant("tool call", "5"),
            Tool("read_file", new { path = "config.txt" }, "# config.txt\n   1: setting=false\n", "6"),
            Tool("list_files", new { }, string.Empty, "7"),
            Tool("list_files", new { }, string.Empty, "8"),
            Tool("list_files", new { }, string.Empty, "9"),
            Tool("list_files", new { }, string.Empty, "10"),
            Tool("list_files", new { }, string.Empty, "11"),
            Tool("list_files", new { }, string.Empty, "12"),
        };

        var result = HistoryFormatter.Format(history);

        Assert.Contains("# config.txt\n   1: setting=true\n", result);
        Assert.Contains("# config.txt\n   1: setting=false\n", result);
        Assert.Equal(1, CountOccurrences(result, "setting=true"));
    }

    [Fact]
    public void Format_KeepsReadAfterWrite_WhenPathSyntaxDiffers()
    {
        var history = new List<SessionHistoryItem>
        {
            User("update config", "0"),
            Tool("read_file", new { path = "config.txt" }, "# config.txt\n   1: before\n", "1"),
            Tool("write_file", new { path = "./config.txt", content = "after\n" }, "wrote config.txt", "2"),
            Tool("read_file", new { path = "config.txt" }, "# config.txt\n   1: after\n", "3"),
            Tool("list_files", new { }, string.Empty, "4"),
            Tool("list_files", new { }, string.Empty, "5"),
            Tool("list_files", new { }, string.Empty, "6"),
            Tool("list_files", new { }, string.Empty, "7"),
            Tool("list_files", new { }, string.Empty, "8"),
            Tool("list_files", new { }, string.Empty, "9"),
        };

        var result = HistoryFormatter.Format(history);

        Assert.Contains("before", result);
        Assert.Contains("after", result);
    }

    [Fact]
    public void Format_KeepsRepeatedRecentReads()
    {
        var history = new List<SessionHistoryItem>
        {
            User("inspect", "0"),
            Assistant("tool call", "1"),
            Tool("list_files", new { path = "." }, "[F] a.txt", "2"),
            Assistant("tool call", "3"),
            Tool("search", new { pattern = "name", path = "." }, "a.txt:1:name", "4"),
            Assistant("tool call", "5"),
            Tool("read_file", new { path = "a.txt" }, "# a.txt\n   1: one\n", "6"),
            Assistant("tool call", "7"),
            Tool("read_file", new { path = "a.txt" }, "# a.txt\n   1: one\n", "8"),
        };

        var result = HistoryFormatter.Format(history);

        Assert.Equal(2, CountOccurrences(result, "# a.txt"));
    }

    [Fact]
    public void Format_ClipsLargeTranscript()
    {
        var large = new string('x', 13000);
        var history = new List<SessionHistoryItem>
        {
            User(large, "0"),
        };

        var result = HistoryFormatter.Format(history);

        Assert.Contains("[truncated", result);
        Assert.True(result.Length < 12350);
    }

    private static SessionHistoryItem User(string content, string createdAt) => new()
    {
        Role = "user",
        Content = content,
        CreatedAt = createdAt,
    };

    private static SessionHistoryItem Assistant(string content, string createdAt) => new()
    {
        Role = "assistant",
        Content = content,
        CreatedAt = createdAt,
    };

    private static SessionHistoryItem Tool(string name, object args, string content, string createdAt) => new()
    {
        Role = "tool",
        Name = name,
        Args = JsonSerializer.SerializeToElement(args),
        Content = content,
        CreatedAt = createdAt,
    };

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }
}
