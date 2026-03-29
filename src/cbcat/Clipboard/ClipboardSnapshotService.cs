using System.Reflection;
using System.Text;
using Cbcat.Cli;
using Cbcat.Json;

namespace Cbcat.Clipboard;

internal static class ClipboardSnapshotService
{
    private const string BinaryOmittedMessage =
        "Binary dump omitted. Re-run with -b, --binary=base64, or --binary=hex.";

    private static readonly HashSet<string> RegisteredTextFormats =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "HTML Format",
            "Rich Text Format",
            "text/html",
            "text/plain",
        };

    public static ClipboardDocument Capture(BinaryOutputMode binaryOutputMode, Assembly assembly)
    {
        var sequenceNumber = ClipboardInterop.GetClipboardSequenceNumberSafe();
        ClipboardOwnerDto? owner = null;
        var formats = new List<ClipboardFormatDto>();

        ClipboardInterop.OpenClipboardOrThrow();
        try
        {
            owner = CreateOwner(ClipboardInterop.TryGetClipboardOwnerInfo());

            uint formatId = 0;
            var index = 1;
            while ((formatId = ClipboardInterop.EnumClipboardFormats(formatId)) != 0)
            {
                formats.Add(ReadFormat(index++, formatId, binaryOutputMode));
            }
        }
        finally
        {
            _ = ClipboardInterop.CloseClipboard();
        }

        return new ClipboardDocument(
            new ToolDto("cbcat", VersionInfo.GetProductVersion(assembly)),
            new ClipboardDto(
                DateTime.UtcNow,
                sequenceNumber,
                formats.Count == 0,
                formats.Count,
                owner,
                formats));
    }

    private static ClipboardOwnerDto? CreateOwner(ClipboardOwnerNativeInfo? owner)
    {
        if (owner is null)
        {
            return null;
        }

        return new ClipboardOwnerDto(
            owner.WindowHandle,
            owner.WindowTitle,
            owner.ProcessId,
            owner.ProcessName,
            owner.ProcessPath);
    }

    private static ClipboardFormatDto ReadFormat(int index, uint formatId, BinaryOutputMode binaryOutputMode)
    {
        var formatName = ClipboardFormatNames.GetName(formatId);

        return formatId switch
        {
            ClipboardInterop.CF_BITMAP => ReadUnavailableFormat(
                index,
                formatId,
                formatName,
                "Bitmap",
                0,
                "CF_BITMAP is handle-backed and raw dumping is not implemented in v1."),
            ClipboardInterop.CF_HDROP => ReadFileDropFormat(index, formatId, formatName),
            ClipboardInterop.CF_DIB or ClipboardInterop.CF_DIBV5 =>
                ReadBinaryMemoryFormat(index, formatId, formatName, binaryOutputMode),
            ClipboardInterop.CF_UNICODETEXT or ClipboardInterop.CF_TEXT or ClipboardInterop.CF_OEMTEXT =>
                ReadTextFormat(index, formatId, formatName),
            _ when RegisteredTextFormats.Contains(formatName) =>
                ReadTextFormat(index, formatId, formatName),
            _ => ReadGenericFormat(index, formatId, formatName, binaryOutputMode),
        };
    }

    private static ClipboardFormatDto ReadUnavailableFormat(
        int index,
        uint formatId,
        string formatName,
        string handleType,
        long sizeBytes,
        string message)
    {
        return new ClipboardFormatDto(
            index,
            formatId,
            formatName,
            handleType,
            sizeBytes,
            new ClipboardDumpDto
            {
                Type = "unavailable",
                Message = message,
            });
    }

    private static ClipboardFormatDto ReadFileDropFormat(int index, uint formatId, string formatName)
    {
        var sizeBytes = ClipboardInterop.GetHGlobalSize(formatId);
        var paths = ClipboardInterop.GetDroppedFiles();

        return new ClipboardFormatDto(
            index,
            formatId,
            formatName,
            "Memory",
            sizeBytes,
            new ClipboardDumpDto
            {
                Type = "text",
                Text = string.Join("\r\n", paths),
            });
    }

    private static ClipboardFormatDto ReadTextFormat(int index, uint formatId, string formatName)
    {
        var bytes = ClipboardInterop.GetHGlobalBytes(formatId);

        return new ClipboardFormatDto(
            index,
            formatId,
            formatName,
            "Memory",
            bytes.Length,
            new ClipboardDumpDto
            {
                Type = "text",
                Text = DecodeText(formatId, bytes),
            });
    }

    private static ClipboardFormatDto ReadGenericFormat(
        int index,
        uint formatId,
        string formatName,
        BinaryOutputMode binaryOutputMode)
    {
        try
        {
            return ReadBinaryMemoryFormat(index, formatId, formatName, binaryOutputMode);
        }
        catch (ClipboardException)
        {
            return ReadUnavailableFormat(
                index,
                formatId,
                formatName,
                "Handle",
                0,
                "Format uses a handle type that cbcat does not decode yet.");
        }
    }

    private static ClipboardFormatDto ReadBinaryMemoryFormat(
        int index,
        uint formatId,
        string formatName,
        BinaryOutputMode binaryOutputMode)
    {
        var bytes = ClipboardInterop.GetHGlobalBytes(formatId);

        return new ClipboardFormatDto(
            index,
            formatId,
            formatName,
            "Memory",
            bytes.Length,
            BuildBinaryFormatDump(bytes, binaryOutputMode));
    }

    private static ClipboardDumpDto BuildBinaryFormatDump(byte[] bytes, BinaryOutputMode binaryOutputMode)
    {
        return new ClipboardDumpDto
        {
            Type = "binary",
            Preview = HexDumpBuilder.BuildPreview(bytes),
            Content = binaryOutputMode switch
            {
                BinaryOutputMode.None => new BinaryContentDto
                {
                    State = "omitted",
                    Message = BinaryOmittedMessage,
                },
                BinaryOutputMode.Base64 => new BinaryContentDto
                {
                    State = "included",
                    Encoding = "base64",
                    DataBase64 = Convert.ToBase64String(bytes),
                },
                BinaryOutputMode.HexDump => new BinaryContentDto
                {
                    State = "included",
                    Encoding = "hex-dump",
                    BytesPerRow = HexDumpBuilder.DefaultBytesPerRow,
                    Rows = HexDumpBuilder.BuildFull(bytes).Rows,
                },
                _ => throw new InvalidOperationException($"Unsupported binary output mode {binaryOutputMode}."),
            },
        };
    }

    private static string DecodeText(uint formatId, byte[] bytes)
    {
        if (formatId == ClipboardInterop.CF_UNICODETEXT)
        {
            return TrimTrailingNulls(Encoding.Unicode.GetString(bytes));
        }

        if (formatId == ClipboardInterop.CF_TEXT)
        {
            return Encoding.Default.GetString(TrimAtNull(bytes));
        }

        if (formatId == ClipboardInterop.CF_OEMTEXT)
        {
            var encoding = Encoding.GetEncoding(ClipboardInterop.GetOemCodePage());
            return encoding.GetString(TrimAtNull(bytes));
        }

        if (TryDecodeUtf8(bytes, out var utf8Text))
        {
            return TrimTrailingNulls(utf8Text);
        }

        if (LooksLikeUtf16(bytes))
        {
            return TrimTrailingNulls(Encoding.Unicode.GetString(bytes));
        }

        return Encoding.Default.GetString(TrimAtNull(bytes));
    }

    private static bool TryDecodeUtf8(byte[] bytes, out string text)
    {
        try
        {
            text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(TrimAtNull(bytes));
            return true;
        }
        catch
        {
            text = string.Empty;
            return false;
        }
    }

    private static bool LooksLikeUtf16(byte[] bytes)
    {
        if (bytes.Length < 2 || bytes.Length % 2 != 0)
        {
            return false;
        }

        var zeroOddBytes = 0;
        var sampleCount = Math.Min(bytes.Length / 2, 16);
        for (var index = 0; index < sampleCount; index++)
        {
            if (bytes[index * 2 + 1] == 0)
            {
                zeroOddBytes++;
            }
        }

        return zeroOddBytes >= sampleCount / 2;
    }

    private static byte[] TrimAtNull(byte[] bytes)
    {
        var index = Array.IndexOf(bytes, (byte)0);
        return index < 0 ? bytes : bytes[..index];
    }

    private static string TrimTrailingNulls(string value) => value.TrimEnd('\0');
}
