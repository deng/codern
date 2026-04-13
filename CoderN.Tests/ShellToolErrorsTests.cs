namespace CoderN.Tests;

public sealed class ShellToolErrorsTests
{
    [Fact]
    public void FromException_MapsTimeoutAndIoToStableErrors()
    {
        Assert.StartsWith("error: ", ShellToolErrors.FromException(new TimeoutException("timed out")));
        Assert.Equal("error: broken pipe", ShellToolErrors.FromException(new IOException("broken pipe")));
    }
}
