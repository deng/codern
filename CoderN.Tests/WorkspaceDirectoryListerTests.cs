namespace CoderN.Tests;

public sealed class WorkspaceDirectoryListerTests
{
    [Fact]
    public void ListEntries_HidesInternalAgentState()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-list-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(Path.Combine(root, ".codern"));
        Directory.CreateDirectory(Path.Combine(root, ".git"));
        File.WriteAllText(Path.Combine(root, "hello.txt"), "hi\n");

        var ok = WorkspaceDirectoryLister.TryListEntries(
            root,
            root,
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".codern", ".git" },
            out var result,
            out var error);

        Assert.True(ok);
        Assert.Null(error);
        var entries = result!;
        var joined = string.Join(Environment.NewLine, entries);
        Assert.DoesNotContain(".codern", joined);
        Assert.DoesNotContain(".git", joined);
        Assert.Contains("[F] hello.txt", joined);
    }

    [Fact]
    public void ListEntries_ListsDirectoriesBeforeFiles_AndSortsByName()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-list-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(Path.Combine(root, "z-dir"));
        Directory.CreateDirectory(Path.Combine(root, "a-dir"));
        File.WriteAllText(Path.Combine(root, "b.txt"), "b");
        File.WriteAllText(Path.Combine(root, "a.txt"), "a");

        var ok = WorkspaceDirectoryLister.TryListEntries(root, root, new HashSet<string>(StringComparer.OrdinalIgnoreCase), out var result, out var error);

        Assert.True(ok);
        Assert.Null(error);
        var entries = result!;
        Assert.Equal(
        [
            "[D] a-dir",
            "[D] z-dir",
            "[F] a.txt",
            "[F] b.txt",
        ],
        entries);
    }

    [Fact]
    public void TryListEntries_ReturnsError_WhenDirectoryDoesNotExist()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-list-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        var ok = WorkspaceDirectoryLister.TryListEntries(
            root,
            Path.Combine(root, "missing"),
            new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            out var result,
            out var error);

        Assert.False(ok);
        Assert.Null(result);
        Assert.Equal("error: path not found", error);
    }
}
