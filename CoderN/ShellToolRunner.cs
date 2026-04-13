namespace CoderN;

internal static class ShellToolRunner
{
    public static async Task<(ProcessResult? Result, string? Error)> TryRunAsync(
        string command,
        string workingDirectory,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await ProcessRunner.RunShellAsync(command, workingDirectory, timeout, cancellationToken);
            return (result, null);
        }
        catch (Exception exception) when (exception is TimeoutException or IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return (null, ShellToolErrors.FromException(exception));
        }
    }
}
