namespace CoderN;

internal static class WorkspacePathResolver
{
    public static string Resolve(string workspaceRoot, string rawPath)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(workspaceRoot));
        var candidate = Path.IsPathRooted(rawPath) ? rawPath : Path.Combine(root, rawPath);
        var fullCandidate = Path.GetFullPath(candidate);
        var relative = Path.GetRelativePath(root, fullCandidate);

        if (EscapesRoot(relative))
        {
            throw new InvalidOperationException($"path escapes workspace: {rawPath}");
        }

        var current = root;
        foreach (var segment in SplitRelativePath(relative))
        {
            current = ResolveNextSegment(current, segment);
        }

        var resolvedRelative = Path.GetRelativePath(root, current);
        if (EscapesRoot(resolvedRelative))
        {
            throw new InvalidOperationException($"path escapes workspace: {rawPath}");
        }

        return current;
    }

    private static IEnumerable<string> SplitRelativePath(string relativePath)
    {
        return relativePath
            .Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
    }

    private static bool EscapesRoot(string relativePath)
    {
        return relativePath == ".."
            || relativePath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || relativePath.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal)
            || Path.IsPathRooted(relativePath);
    }

    private static string ResolveNextSegment(string current, string segment)
    {
        var next = Path.GetFullPath(Path.Combine(current, segment));

        FileSystemInfo? info = null;
        if (Directory.Exists(next))
        {
            info = new DirectoryInfo(next);
        }
        else if (File.Exists(next))
        {
            info = new FileInfo(next);
        }

        if (info is null)
        {
            return next;
        }

        var resolvedTarget = info.ResolveLinkTarget(returnFinalTarget: true);
        return resolvedTarget is null ? info.FullName : Path.GetFullPath(resolvedTarget.FullName);
    }
}
