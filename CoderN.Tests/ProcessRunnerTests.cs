using System.Runtime.InteropServices;

namespace CoderN.Tests;

public sealed class ProcessRunnerTests
{
    [Fact]
    public async Task RunAsync_CapturesStdoutAndStderr()
    {
        var workingDirectory = Directory.GetCurrentDirectory();
        var result = await ProcessRunner.RunAsync(
            ShellExecutable(),
            ShellArgs("printf 'out'; printf 'err' >&2"),
            workingDirectory,
            TimeSpan.FromSeconds(5));

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("out", result.Stdout);
        Assert.Equal("err", result.Stderr);
    }

    [Fact]
    public async Task RunAsync_ThrowsTimeoutException_WhenCommandExceedsTimeout()
    {
        var workingDirectory = Directory.GetCurrentDirectory();

        var exception = await Assert.ThrowsAsync<TimeoutException>(() =>
            ProcessRunner.RunAsync(
                ShellExecutable(),
                ShellArgs(SleepCommand()),
                workingDirectory,
                TimeSpan.FromMilliseconds(100)));

        Assert.Contains("timed out", exception.Message);
    }

    [Fact]
    public async Task RunShellAsync_ExecutesInGivenWorkingDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), "codern-process-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        await File.WriteAllTextAsync(Path.Combine(root, "marker.txt"), "ok");

        var result = await ProcessRunner.RunShellAsync("pwd", root, TimeSpan.FromSeconds(5));

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(Path.GetFileName(root), result.Stdout);
    }

    private static string ShellExecutable() =>
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "cmd.exe" : "/bin/zsh";

    private static string[] ShellArgs(string command) =>
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? ["/c", command]
            : ["-lc", command];

    private static string SleepCommand() =>
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? "ping 127.0.0.1 -n 3 > nul"
            : "sleep 2";
}
