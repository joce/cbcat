using Cbcat.Json;

namespace Cbcat.Clipboard;

internal static class HexDumpBuilder
{
    public const int DefaultBytesPerRow = 16;
    public const int DefaultPreviewRows = 2;

    public static HexDumpDto BuildPreview(byte[] bytes) =>
        Build(bytes, DefaultBytesPerRow, DefaultPreviewRows);

    public static HexDumpDto BuildFull(byte[] bytes) =>
        Build(bytes, DefaultBytesPerRow, int.MaxValue);

    public static HexDumpDto Build(byte[] bytes, int bytesPerRow, int maxRows)
    {
        ArgumentNullException.ThrowIfNull(bytes);

        var rows = new List<HexDumpRowDto>();
        var rowCount = 0;
        for (var offset = 0; offset < bytes.Length && rowCount < maxRows; offset += bytesPerRow, rowCount++)
        {
            var length = Math.Min(bytesPerRow, bytes.Length - offset);
            var slice = bytes.AsSpan(offset, length);
            rows.Add(
                new HexDumpRowDto(
                    offset,
                    offset.ToString("X8"),
                    string.Join(" ", slice.ToArray().Select(static value => value.ToString("X2"))),
                    BuildAscii(slice)));
        }

        return new HexDumpDto("hex-dump", bytesPerRow, rows);
    }

    private static string BuildAscii(ReadOnlySpan<byte> bytes)
    {
        var chars = new char[bytes.Length];
        for (var index = 0; index < bytes.Length; index++)
        {
            var value = bytes[index];
            chars[index] = value is >= 32 and <= 126 ? (char)value : '.';
        }

        return new string(chars);
    }
}
