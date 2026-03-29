using System.Collections.ObjectModel;

namespace Cbcat.Clipboard;

internal static class ClipboardFormatNames
{
    private static readonly ReadOnlyDictionary<uint, string> StandardNames =
        new(
            new Dictionary<uint, string>
            {
                [ClipboardInterop.CF_TEXT] = "CF_TEXT",
                [ClipboardInterop.CF_BITMAP] = "CF_BITMAP",
                [ClipboardInterop.CF_METAFILEPICT] = "CF_METAFILEPICT",
                [ClipboardInterop.CF_SYLK] = "CF_SYLK",
                [ClipboardInterop.CF_DIF] = "CF_DIF",
                [ClipboardInterop.CF_TIFF] = "CF_TIFF",
                [ClipboardInterop.CF_OEMTEXT] = "CF_OEMTEXT",
                [ClipboardInterop.CF_DIB] = "CF_DIB",
                [ClipboardInterop.CF_PALETTE] = "CF_PALETTE",
                [ClipboardInterop.CF_PENDATA] = "CF_PENDATA",
                [ClipboardInterop.CF_RIFF] = "CF_RIFF",
                [ClipboardInterop.CF_WAVE] = "CF_WAVE",
                [ClipboardInterop.CF_UNICODETEXT] = "CF_UNICODETEXT",
                [ClipboardInterop.CF_ENHMETAFILE] = "CF_ENHMETAFILE",
                [ClipboardInterop.CF_HDROP] = "CF_HDROP",
                [ClipboardInterop.CF_LOCALE] = "CF_LOCALE",
                [ClipboardInterop.CF_DIBV5] = "CF_DIBV5",
            });

    public static string GetName(uint formatId)
    {
        if (StandardNames.TryGetValue(formatId, out var standardName))
        {
            return standardName;
        }

        var registeredName = ClipboardInterop.GetClipboardFormatName(formatId);
        return string.IsNullOrWhiteSpace(registeredName)
            ? $"FORMAT_{formatId}"
            : registeredName;
    }

    public static bool IsStandardFormat(uint formatId) => formatId < 0xC000;
}

