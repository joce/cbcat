using Cbcat.Clipboard;

namespace Cbcat.Tests.Unit;

public sealed class ClipboardFormatNamesTests
{
    [Fact]
    public void GetName_KnownStandardFormat_ReturnsConstantName()
    {
        Assert.Equal("CF_UNICODETEXT", ClipboardFormatNames.GetName(ClipboardInterop.CF_UNICODETEXT));
    }

    [Fact]
    public void GetName_UnknownUnregisteredFormat_FallsBackToNumericName()
    {
        Assert.Equal("FORMAT_49152", ClipboardFormatNames.GetName(49152));
    }

    [Fact]
    public void IsStandardFormat_UsesWindowsRegisteredFormatBoundary()
    {
        Assert.True(ClipboardFormatNames.IsStandardFormat(ClipboardInterop.CF_DIBV5));
        Assert.False(ClipboardFormatNames.IsStandardFormat(0xC000));
    }
}
