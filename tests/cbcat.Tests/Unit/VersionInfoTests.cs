namespace Cbcat.Tests.Unit;

public sealed class VersionInfoTests
{
    [Fact]
    public void FormatDisplayVersion_UsesProjectNamePrefix()
    {
        Assert.Equal("cbcat 1.2.3", VersionInfo.FormatDisplayVersion("1.2.3"));
    }
}
