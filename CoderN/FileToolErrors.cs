using System.Text;

namespace CoderN;

internal static class FileToolErrors
{
    public static string FromException(Exception exception) =>
        exception switch
        {
            UnauthorizedAccessException => "error: access denied",
            DirectoryNotFoundException => "error: path not found",
            FileNotFoundException => "error: path not found",
            DecoderFallbackException => "error: file is not valid UTF-8 text",
            IOException io when !string.IsNullOrWhiteSpace(io.Message) => $"error: {io.Message}",
            _ => "error: file operation failed",
        };
}
