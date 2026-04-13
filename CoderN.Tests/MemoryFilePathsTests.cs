namespace CoderN.Tests;

public sealed class MemoryFilePathsTests
{
    [Fact]
    public void Normalize_ConvertsAbsolutePathToWorkspaceRelative()
    {
        var root = "/tmp/project";
        var path = "/tmp/project/src/App.cs";

        var normalized = MemoryFilePaths.Normalize(root, path);

        Assert.Equal("src/App.cs", normalized);
    }

    [Fact]
    public void Normalize_StripsLeadingDotSlashFromRelativePath()
    {
        var normalized = MemoryFilePaths.Normalize("/tmp/project", "./src/App.cs");

        Assert.Equal("src/App.cs", normalized);
    }

    [Fact]
    public void Normalize_PreservesSimpleRelativePath()
    {
        var normalized = MemoryFilePaths.Normalize("/tmp/project", "README.md");

        Assert.Equal("README.md", normalized);
    }
}
