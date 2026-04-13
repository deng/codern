namespace CoderN.Tests;

public sealed class ShellToolRunnerTests
{
    [Fact]
    public async Task TryRunAsync_ReturnsProcessResult_ForSuccessfulCommand()
    {
        var (result, error) = await ShellToolRunner.TryRunAsync("printf 'ok'", Directory.GetCurrentDirectory(), TimeSpan.FromSeconds(5));

        Assert.Null(error);
        Assert.NotNull(result);
        Assert.Equal(0, result.ExitCode);
        Assert.Equal("ok", result.Stdout);
    }

    [Fact]
    public async Task TryRunAsync_ReturnsError_ForTimeout()
    {
        var (result, error) = await ShellToolRunner.TryRunAsync("sleep 2", Directory.GetCurrentDirectory(), TimeSpan.FromMilliseconds(100));

        Assert.Null(result);
        Assert.NotNull(error);
        Assert.StartsWith("error: ", error);
    }
}
