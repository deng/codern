using System.Text;

namespace CoderN.Tests;

public sealed class FileToolErrorsTests
{
    [Fact]
    public void FromException_MapsCommonExceptionsToStableMessages()
    {
        Assert.Equal("error: access denied", FileToolErrors.FromException(new UnauthorizedAccessException()));
        Assert.Equal("error: path not found", FileToolErrors.FromException(new FileNotFoundException()));
        Assert.Equal("error: path not found", FileToolErrors.FromException(new DirectoryNotFoundException()));
        Assert.Equal("error: file is not valid UTF-8 text", FileToolErrors.FromException(new DecoderFallbackException()));
    }

    [Fact]
    public void FromException_UsesIoMessage_WhenAvailable()
    {
        var error = FileToolErrors.FromException(new IOException("disk issue"));

        Assert.Equal("error: disk issue", error);
    }
}
