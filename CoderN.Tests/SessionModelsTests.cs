using System.Text.Json;

namespace CoderN.Tests;

public sealed class SessionModelsTests
{
    [Fact]
    public void CreateNew_InitializesExpectedDefaults()
    {
        var session = PersistedSession.CreateNew("/tmp/workspace");

        Assert.Equal("/tmp/workspace", session.WorkspaceRoot);
        Assert.NotEmpty(session.Id);
        Assert.True(session.Id.Length <= 22);
        Assert.NotEmpty(session.CreatedAt);
        Assert.Empty(session.History);
        Assert.NotNull(session.Memory);
        Assert.Empty(session.Memory.Files);
        Assert.Empty(session.Memory.Notes);
        Assert.False(session.FrameworkSession.HasValue);
    }

    [Fact]
    public void PersistedSession_SerializesWithExpectedJsonPropertyNames()
    {
        var session = new PersistedSession
        {
            Id = "session-1",
            CreatedAt = "2026-04-07T00:00:00Z",
            WorkspaceRoot = "/tmp/workspace",
            Memory = new SessionMemory
            {
                Task = "inspect repo",
                Files = ["README.md"],
                Notes = ["note"],
            },
            History =
            [
                new SessionHistoryItem
                {
                    Role = "tool",
                    Name = "read_file",
                    Args = JsonSerializer.SerializeToElement(new { path = "README.md" }),
                    Content = "body",
                    CreatedAt = "2026-04-07T00:00:01Z",
                },
            ],
            FrameworkSession = JsonSerializer.SerializeToElement(new { id = "framework-1" }),
        };

        var json = JsonSerializer.Serialize(session);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.True(root.TryGetProperty("id", out _));
        Assert.True(root.TryGetProperty("created_at", out _));
        Assert.True(root.TryGetProperty("workspace_root", out _));
        Assert.True(root.TryGetProperty("memory", out var memory));
        Assert.True(root.TryGetProperty("history", out var history));
        Assert.True(root.TryGetProperty("framework_session", out var framework));
        Assert.Equal("inspect repo", memory.GetProperty("task").GetString());
        Assert.Equal("README.md", memory.GetProperty("files")[0].GetString());
        Assert.Equal("note", memory.GetProperty("notes")[0].GetString());
        Assert.Equal("tool", history[0].GetProperty("role").GetString());
        Assert.Equal("read_file", history[0].GetProperty("name").GetString());
        Assert.Equal("README.md", history[0].GetProperty("args").GetProperty("path").GetString());
        Assert.Equal("2026-04-07T00:00:01Z", history[0].GetProperty("created_at").GetString());
        Assert.Equal("framework-1", framework.GetProperty("id").GetString());
    }

    [Fact]
    public void SessionHistoryItem_OmitsNullOptionalFields_WhenSerialized()
    {
        var item = new SessionHistoryItem
        {
            Role = "assistant",
            Content = "done",
            CreatedAt = "2026-04-07T00:00:00Z",
        };

        var json = JsonSerializer.Serialize(item);

        Assert.Contains("\"role\":\"assistant\"", json);
        Assert.Contains("\"content\":\"done\"", json);
        Assert.Contains("\"created_at\":\"2026-04-07T00:00:00Z\"", json);
        Assert.DoesNotContain("\"name\":", json);
        Assert.DoesNotContain("\"args\":", json);
    }
}
