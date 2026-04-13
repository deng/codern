namespace CoderN.Tests;

public sealed class TextUtilTests
{
    [Fact]
    public void Clip_ReturnsOriginalText_WhenWithinLimit()
    {
        var result = TextUtil.Clip("hello", 10);

        Assert.Equal("hello", result);
    }

    [Fact]
    public void Clip_AppendsTruncationNotice_WhenPastLimit()
    {
        var result = TextUtil.Clip("abcdefghij", 5);

        Assert.Equal("abcde\n...[truncated 5 chars]", result);
    }

    [Fact]
    public void Middle_NormalizesNewlines_AndKeepsBothEnds()
    {
        var result = TextUtil.Middle("alpha\nbeta\ngamma", 10);

        Assert.Equal("alp...amma", result);
    }

    [Fact]
    public void JoinLines_JoinsWithoutTrailingNewline()
    {
        var result = TextUtil.JoinLines(["one", "two", "three"]);

        Assert.Equal("one\ntwo\nthree", result.Replace("\r", string.Empty, StringComparison.Ordinal));
    }
}
