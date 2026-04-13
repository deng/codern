namespace CoderN.Tests;

public sealed class WorkspaceToolPathTests
{
    [Fact]
    public void TryResolve_ReturnsResolvedPath_ForWorkspacePath()
    {
        var root = CreateWorkspace();
        var ok = WorkspaceToolPath.TryResolve(root, "nested/file.txt", out var resolvedPath, out var error);

        Assert.True(ok);
        Assert.Equal(Path.Combine(root, "nested", "file.txt"), resolvedPath);
        Assert.Null(error);
    }

    [Fact]
    public void TryResolve_ReturnsToolError_ForEscapingPath()
    {
        var root = CreateWorkspace();
        var ok = WorkspaceToolPath.TryResolve(root, "../secret.txt", out var resolvedPath, out var error);

        Assert.False(ok);
        Assert.Null(resolvedPath);
        Assert.Equal("error: path escapes workspace: ../secret.txt", error);
    }

    private static string CreateWorkspace()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-tool-path-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }
}
