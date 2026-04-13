namespace CoderN.Tests;

public sealed class ApprovalPromptTests
{
    [Fact]
    public void Build_IncludesToolNameAndSerializedArgs()
    {
        var prompt = ApprovalPrompt.Build("write_file", new Dictionary<string, object?>
        {
            ["path"] = "README.md",
            ["content_length"] = 12,
        });

        Assert.StartsWith("approve write_file ", prompt);
        Assert.Contains("\"path\":\"README.md\"", prompt);
        Assert.Contains("\"content_length\":12", prompt);
        Assert.EndsWith("? [y/N] ", prompt);
    }

    [Theory]
    [InlineData("y")]
    [InlineData("Y")]
    [InlineData("yes")]
    [InlineData(" YES ")]
    public void IsApproved_ReturnsTrue_ForAffirmativeAnswers(string answer)
    {
        Assert.True(ApprovalPrompt.IsApproved(answer));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("n")]
    [InlineData("no")]
    [InlineData("anything else")]
    public void IsApproved_ReturnsFalse_ForNonAffirmativeAnswers(string? answer)
    {
        Assert.False(ApprovalPrompt.IsApproved(answer));
    }
}
