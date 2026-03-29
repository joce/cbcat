using Cbcat.Clipboard;

namespace Cbcat.Tests.Unit;

public sealed class HexDumpBuilderTests
{
    [Fact]
    public void BuildPreview_FormatsHexAndAscii()
    {
        var dump = HexDumpBuilder.BuildPreview([0x41, 0x00, 0x7F]);

        var row = Assert.Single(dump.Rows);
        Assert.Equal("hex-dump", dump.Format);
        Assert.Equal(16, dump.BytesPerRow);
        Assert.Equal("00000000", row.OffsetHex);
        Assert.Equal("41 00 7F", row.Hex);
        Assert.Equal("A..", row.Ascii);
    }

    [Fact]
    public void BuildFull_AddsAdditionalRows()
    {
        var bytes = Enumerable.Range(0, 20).Select(static value => (byte)value).ToArray();

        var dump = HexDumpBuilder.BuildFull(bytes);

        Assert.Equal(2, dump.Rows.Count);
        Assert.Equal(16, dump.Rows[1].Offset);
        Assert.Equal("00000010", dump.Rows[1].OffsetHex);
    }
}
