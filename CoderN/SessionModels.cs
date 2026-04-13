using System.Text.Json;
using System.Text.Json.Serialization;

namespace CoderN;

public sealed class SessionMemory
{
    [JsonPropertyName("task")]
    public string Task { get; set; } = string.Empty;

    [JsonPropertyName("files")]
    public List<string> Files { get; set; } = [];

    [JsonPropertyName("notes")]
    public List<string> Notes { get; set; } = [];
}

public sealed class SessionHistoryItem
{
    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name { get; set; }

    [JsonPropertyName("args")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Args { get; set; }

    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;

    [JsonPropertyName("created_at")]
    public string CreatedAt { get; set; } = string.Empty;
}

public sealed class PersistedSession
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("created_at")]
    public string CreatedAt { get; set; } = string.Empty;

    [JsonPropertyName("workspace_root")]
    public string WorkspaceRoot { get; set; } = string.Empty;

    [JsonPropertyName("memory")]
    public SessionMemory Memory { get; set; } = new();

    [JsonPropertyName("history")]
    public List<SessionHistoryItem> History { get; set; } = [];

    [JsonPropertyName("framework_session")]
    public JsonElement? FrameworkSession { get; set; }

    public static PersistedSession CreateNew(string workspaceRoot)
    {
        return new PersistedSession
        {
            Id = $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}"[..22],
            CreatedAt = DateTimeOffset.UtcNow.ToString("O"),
            WorkspaceRoot = workspaceRoot,
            Memory = new SessionMemory(),
        };
    }
}
