namespace CoderN.Tests;

public sealed class ToolCallGuardTests
{
    [Fact]
    public void TryBegin_RejectsRepeatedIdenticalToolCall()
    {
        var guard = new ToolCallGuard();
        guard.Reset();

        Assert.True(guard.TryBegin(6, "list_files", new { }, out _));
        Assert.True(guard.TryBegin(6, "list_files", new { }, out _));
        Assert.False(guard.TryBegin(6, "list_files", new { }, out var error));
        Assert.Equal("error: repeated identical tool call for list_files; choose a different tool or return a final answer", error);
    }

    [Fact]
    public void TryBegin_RejectsAfterStepLimit()
    {
        var guard = new ToolCallGuard();
        guard.Reset();

        Assert.True(guard.TryBegin(1, "list_files", new { path = "." }, out _));
        Assert.False(guard.TryBegin(1, "read_file", new { path = "a.txt" }, out var error));
        Assert.Equal("error: step limit reached for this request; return a final answer", error);
    }

    [Fact]
    public void Reset_ClearsRecentCallHistory()
    {
        var guard = new ToolCallGuard();
        guard.Reset();

        Assert.True(guard.TryBegin(6, "list_files", new { }, out _));
        Assert.True(guard.TryBegin(6, "list_files", new { }, out _));
        Assert.False(guard.TryBegin(6, "list_files", new { }, out _));

        guard.Reset();

        Assert.True(guard.TryBegin(6, "list_files", new { }, out _));
    }
}
