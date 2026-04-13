using System.Text;

namespace CoderN;

internal static class FileToolIO
{
    public static async Task<(string[]? Lines, string? Error)> TryReadAllLinesAsync(string path)
    {
        try
        {
            return (await File.ReadAllLinesAsync(path), null);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException or DecoderFallbackException)
        {
            return (null, FileToolErrors.FromException(exception));
        }
    }

    public static async Task<(string? Text, string? Error)> TryReadAllTextAsync(string path)
    {
        try
        {
            return (await File.ReadAllTextAsync(path), null);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException or DecoderFallbackException)
        {
            return (null, FileToolErrors.FromException(exception));
        }
    }

    public static async Task<string?> TryWriteAllTextAsync(string path, string content)
    {
        try
        {
            await File.WriteAllTextAsync(path, content);
            return null;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            return FileToolErrors.FromException(exception);
        }
    }

    public static string? TryEnsureParentDirectory(string path)
    {
        var parent = Path.GetDirectoryName(path);
        if (string.IsNullOrEmpty(parent))
        {
            return null;
        }

        try
        {
            Directory.CreateDirectory(parent);
            return null;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            return FileToolErrors.FromException(exception);
        }
    }

    public static (IEnumerable<string>? Files, string? Error) TryEnumerateFiles(string path)
    {
        try
        {
            return (Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories), null);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or DirectoryNotFoundException or IOException)
        {
            return (null, FileToolErrors.FromException(exception));
        }
    }
}
