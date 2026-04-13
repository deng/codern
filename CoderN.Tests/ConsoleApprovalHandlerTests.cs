namespace CoderN.Tests;

public sealed class ConsoleApprovalHandlerTests
{
    [Fact]
    public async Task RequestApprovalAsync_UsesApprovalPromptParser()
    {
        var originalIn = Console.In;
        var originalOut = Console.Out;
        using var input = new StringReader("yes\n");
        using var output = new StringWriter();
        Console.SetIn(input);
        Console.SetOut(output);

        try
        {
            var handler = new ConsoleApprovalHandler();
            var approved = await handler.RequestApprovalAsync("write_file", new Dictionary<string, object?>
            {
                ["path"] = "README.md",
            });

            Assert.True(approved);
            Assert.Contains("approve write_file", output.ToString());
        }
        finally
        {
            Console.SetIn(originalIn);
            Console.SetOut(originalOut);
        }
    }
}
