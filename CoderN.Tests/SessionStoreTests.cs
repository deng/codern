namespace CoderN.Tests;

public sealed class SessionStoreTests
{
    [Fact]
    public void Latest_ReturnsNull_WhenStoreIsEmpty()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-store-" + Guid.NewGuid().ToString("N"));
        var store = new SessionStore(root);

        Assert.Null(store.Latest());
    }

    [Fact]
    public void Constructor_DoesNotCreateStoreDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-store-" + Guid.NewGuid().ToString("N"));

        _ = new SessionStore(root);

        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public async Task SaveLoadAndLatest_WorkAsExpected()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-store-" + Guid.NewGuid().ToString("N"));
        var store = new SessionStore(root);

        var first = PersistedSession.CreateNew("/tmp/workspace");
        first.Memory.Task = "first";
        await store.SaveAsync(first);

        await Task.Delay(20);

        var second = PersistedSession.CreateNew("/tmp/workspace");
        second.Memory.Task = "second";
        await store.SaveAsync(second);

        var latest = store.Latest();
        Assert.Equal(second.Id, latest);

        var loaded = await store.LoadAsync(second.Id);
        Assert.Equal("second", loaded.Memory.Task);
    }

    [Fact]
    public async Task Latest_BreaksTimestampTiesByFileName()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-store-" + Guid.NewGuid().ToString("N"));
        var store = new SessionStore(root);

        var first = PersistedSession.CreateNew("/tmp/workspace");
        first.Id = "20260408-aaaa";
        await store.SaveAsync(first);

        var second = PersistedSession.CreateNew("/tmp/workspace");
        second.Id = "20260408-bbbb";
        await store.SaveAsync(second);

        var timestamp = new DateTime(2026, 4, 8, 0, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(store.PathFor(first.Id), timestamp);
        File.SetLastWriteTimeUtc(store.PathFor(second.Id), timestamp);

        Assert.Equal(second.Id, store.Latest());
    }

    [Fact]
    public async Task SaveAndLoad_PreservesHistoryAndFrameworkSession()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-store-" + Guid.NewGuid().ToString("N"));
        var store = new SessionStore(root);
        var session = PersistedSession.CreateNew("/tmp/workspace");
        session.History.Add(new SessionHistoryItem
        {
            Role = "assistant",
            Content = "done",
            CreatedAt = "2026-01-01T00:00:00Z",
        });
        session.FrameworkSession = System.Text.Json.JsonSerializer.SerializeToElement(new { id = "framework-1" });

        await store.SaveAsync(session);
        var loaded = await store.LoadAsync(session.Id);

        Assert.Single(loaded.History);
        Assert.Equal("done", loaded.History[0].Content);
        Assert.True(loaded.FrameworkSession.HasValue);
        Assert.Equal("framework-1", loaded.FrameworkSession.Value.GetProperty("id").GetString());
    }

    [Fact]
    public async Task LoadAsync_ThrowsInvalidData_WhenSessionJsonIsCorrupt()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-store-" + Guid.NewGuid().ToString("N"));
        var store = new SessionStore(root);
        Directory.CreateDirectory(root);
        await File.WriteAllTextAsync(store.PathFor("broken"), "{ not json");

        var exception = await Assert.ThrowsAsync<InvalidDataException>(() => store.LoadAsync("broken"));

        Assert.Equal("session file is invalid: broken", exception.Message);
    }
}
