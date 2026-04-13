namespace CoderN;

internal static class WorkspaceDirectoryLister
{
    public static bool TryListEntries(string workspaceRoot, string directoryPath, ISet<string> ignoredNames, out IReadOnlyList<string>? entries, out string? error)
    {
        try
        {
            entries = Directory
                .EnumerateFileSystemEntries(directoryPath)
                .Select(path => new Entry(path))
                .Where(item => !ignoredNames.Contains(item.Name))
                .OrderBy(item => item.IsFile)
                .ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .Take(200)
                .Select(item =>
                {
                    var relative = Path.GetRelativePath(workspaceRoot, item.Path).Replace('\\', '/');
                    return $"{(item.IsFile ? "[F]" : "[D]")} {relative}";
                })
                .ToList();
            error = null;
            return true;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or DirectoryNotFoundException or IOException)
        {
            entries = null;
            error = FileToolErrors.FromException(exception);
            return false;
        }
    }

    private sealed record Entry(string Path)
    {
        public string Name => System.IO.Path.GetFileName(Path);
        public bool IsFile => File.Exists(Path);
    }
}
