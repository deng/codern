namespace CoderN.Tests;

public sealed class SearchFallbackTests
{
    [Fact]
    public async Task FormatMatches_UsesCaseInsensitiveMatching_ForLowercasePattern()
    {
        var root = CreateRoot();
        var alpha = Path.Combine(root, "alpha.txt");

        var (result, error) = await SearchFallback.FormatMatchesAsync(
            "name",
            root,
            [alpha],
            file => Task.FromResult<(string[]?, string?)>(file == alpha ? (["Name", "other"], null) : (null, null)));

        Assert.Null(error);
        Assert.Equal("alpha.txt:1:Name", result);
    }

    [Fact]
    public async Task FormatMatches_UsesCaseSensitiveMatching_WhenPatternContainsUppercase()
    {
        var root = CreateRoot();
        var alpha = Path.Combine(root, "alpha.txt");

        var (result, error) = await SearchFallback.FormatMatchesAsync(
            "Name",
            root,
            [alpha],
            file => Task.FromResult<(string[]?, string?)>(file == alpha ? (["name", "Name"], null) : (null, null)));

        Assert.Null(error);
        Assert.Equal("alpha.txt:2:Name", result);
    }

    [Fact]
    public async Task FormatMatches_SortsFilesByRelativePath()
    {
        var root = CreateRoot();
        var zeta = Path.Combine(root, "zeta.txt");
        var alpha = Path.Combine(root, "alpha.txt");

        var (result, error) = await SearchFallback.FormatMatchesAsync(
            "match",
            root,
            [zeta, alpha],
            file => Task.FromResult<(string[]?, string?)>(file == alpha ? (["match alpha"], null) : (["match zeta"], null)));

        Assert.Null(error);
        Assert.Equal(
            "alpha.txt:1:match alpha" + Environment.NewLine + "zeta.txt:1:match zeta",
            result);
    }

    [Fact]
    public async Task FormatMatches_UsesRepoRelativeUnixStylePaths()
    {
        var root = CreateRoot();
        var nested = Path.Combine(root, "src", "App.cs");

        var (result, error) = await SearchFallback.FormatMatchesAsync(
            "match",
            root,
            [nested],
            file => Task.FromResult<(string[]?, string?)>(file == nested ? (["match"], null) : (null, null)));

        Assert.Null(error);
        Assert.Equal("src/App.cs:1:match", result);
    }

    private static string CreateRoot() =>
        Path.Combine(Path.GetTempPath(), "codern-search-" + Guid.NewGuid().ToString("N"));
}
