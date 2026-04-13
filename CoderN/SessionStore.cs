using System.IO;
using System.Text.Json;

namespace CoderN;

public sealed class SessionStore
{
    private readonly string _root;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    public SessionStore(string root)
    {
        _root = root;
    }

    public string PathFor(string sessionId) => Path.Combine(_root, $"{sessionId}.json");

    public async Task SaveAsync(PersistedSession session, CancellationToken cancellationToken = default)
    {
        var path = PathFor(session.Id);
        Directory.CreateDirectory(_root);
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, session, _jsonOptions, cancellationToken);
    }

    public async Task<PersistedSession> LoadAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var path = PathFor(sessionId);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"session file not found: {sessionId}", path);
        }

        try
        {
            await using var stream = File.OpenRead(path);
            return (await JsonSerializer.DeserializeAsync<PersistedSession>(stream, _jsonOptions, cancellationToken))
                ?? throw new InvalidDataException($"session file is invalid: {sessionId}");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"session file is invalid: {sessionId}", exception);
        }
    }

    public string? Latest()
    {
        if (!Directory.Exists(_root))
        {
            return null;
        }

        var latest = Directory
            .EnumerateFiles(_root, "*.json", SearchOption.TopDirectoryOnly)
            .Select(path => new FileInfo(path))
            .OrderBy(info => info.LastWriteTimeUtc)
            .ThenBy(info => info.Name, StringComparer.OrdinalIgnoreCase)
            .LastOrDefault();

        return latest is null ? null : Path.GetFileNameWithoutExtension(latest.Name);
    }
}
