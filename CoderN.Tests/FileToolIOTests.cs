namespace CoderN.Tests;

public sealed class FileToolIOTests
{
    [Fact]
    public async Task TryReadAllLinesAsync_ReturnsPathNotFoundError_ForMissingFile()
    {
        var (lines, error) = await FileToolIO.TryReadAllLinesAsync("/tmp/codern-missing-" + Guid.NewGuid().ToString("N"));

        Assert.Null(lines);
        Assert.Equal("error: path not found", error);
    }

    [Fact]
    public async Task TryReadAllTextAsync_ReturnsPathNotFoundError_ForMissingFile()
    {
        var (text, error) = await FileToolIO.TryReadAllTextAsync("/tmp/codern-missing-" + Guid.NewGuid().ToString("N"));

        Assert.Null(text);
        Assert.Equal("error: path not found", error);
    }

    [Fact]
    public async Task TryWriteAllTextAsync_WritesContent_WhenPathIsValid()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-file-io-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, "note.txt");

        var error = await FileToolIO.TryWriteAllTextAsync(path, "hello");

        Assert.Null(error);
        Assert.Equal("hello", await File.ReadAllTextAsync(path));
    }

    [Fact]
    public void TryEnsureParentDirectory_CreatesMissingParentDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-file-io-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(root, "nested", "note.txt");

        var error = FileToolIO.TryEnsureParentDirectory(path);

        Assert.Null(error);
        Assert.True(Directory.Exists(Path.Combine(root, "nested")));
    }

    [Fact]
    public void TryEnumerateFiles_ReturnsPathNotFoundError_ForMissingDirectory()
    {
        var (files, error) = FileToolIO.TryEnumerateFiles("/tmp/codern-missing-dir-" + Guid.NewGuid().ToString("N"));

        Assert.Null(files);
        Assert.Equal("error: path not found", error);
    }
}
