namespace CoderN.Tests;

public sealed class WorkspacePathResolverTests
{
    [Fact]
    public void Resolve_RejectsParentEscape()
    {
        var root = CreateWorkspace();

        var exception = Assert.Throws<InvalidOperationException>(() => WorkspacePathResolver.Resolve(root, "../outside.txt"));

        Assert.Contains("path escapes workspace", exception.Message);
    }

    [Fact]
    public void Resolve_RejectsSymlinkEscape()
    {
        var root = CreateWorkspace();
        var outside = Path.Combine(Path.GetDirectoryName(root)!, Path.GetFileName(root) + "-outside");
        Directory.CreateDirectory(outside);
        var link = Path.Combine(root, "outside-link");

        try
        {
            Directory.CreateSymbolicLink(link, outside);
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or PlatformNotSupportedException or IOException)
        {
            return;
        }

        var ex = Assert.Throws<InvalidOperationException>(() => WorkspacePathResolver.Resolve(root, "outside-link/secret.txt"));
        Assert.Contains("path escapes workspace", ex.Message);
    }

    [Fact]
    public void Resolve_AllowsAbsolutePathInsideWorkspace()
    {
        var root = CreateWorkspace();
        var file = Path.Combine(root, "nested", "file.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        var resolved = WorkspacePathResolver.Resolve(root, file);

        Assert.Equal(Path.GetFullPath(file), resolved);
    }

    [Fact]
    public void Resolve_AllowsNonexistentPathInsideWorkspace()
    {
        var root = CreateWorkspace();

        var resolved = WorkspacePathResolver.Resolve(root, "new/folder/file.txt");

        Assert.Equal(Path.Combine(root, "new", "folder", "file.txt"), resolved);
    }

    [Fact]
    public void Resolve_KeepsFilesystemRootStable()
    {
        var root = Path.GetPathRoot(Directory.GetCurrentDirectory())!;

        var relativeResolved = WorkspacePathResolver.Resolve(root, "tmp");
        var absoluteResolved = WorkspacePathResolver.Resolve(root, Path.Combine(root, "tmp"));

        Assert.Equal(absoluteResolved, relativeResolved);
    }

    private static string CreateWorkspace()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }
}
