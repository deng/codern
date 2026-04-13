namespace CoderN;

internal static class WorkspaceToolPath
{
    public static bool TryResolve(string workspaceRoot, string rawPath, out string? resolvedPath, out string? error)
    {
        try
        {
            resolvedPath = WorkspacePathResolver.Resolve(workspaceRoot, rawPath);
            error = null;
            return true;
        }
        catch (InvalidOperationException exception)
        {
            resolvedPath = null;
            error = $"error: {exception.Message}";
            return false;
        }
    }
}
