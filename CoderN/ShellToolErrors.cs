namespace CoderN;

internal static class ShellToolErrors
{
    public static string FromException(Exception exception) =>
        exception switch
        {
            TimeoutException timeout when !string.IsNullOrWhiteSpace(timeout.Message) => $"error: {timeout.Message}",
            System.ComponentModel.Win32Exception win32 when !string.IsNullOrWhiteSpace(win32.Message) => $"error: {win32.Message}",
            InvalidOperationException invalidOperation when !string.IsNullOrWhiteSpace(invalidOperation.Message) => $"error: {invalidOperation.Message}",
            IOException io when !string.IsNullOrWhiteSpace(io.Message) => $"error: {io.Message}",
            _ => "error: shell execution failed",
        };
}
