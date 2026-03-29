using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Cbcat.Clipboard;

internal static class ClipboardInterop
{
    public const uint CF_TEXT = 1;
    public const uint CF_BITMAP = 2;
    public const uint CF_METAFILEPICT = 3;
    public const uint CF_SYLK = 4;
    public const uint CF_DIF = 5;
    public const uint CF_TIFF = 6;
    public const uint CF_OEMTEXT = 7;
    public const uint CF_DIB = 8;
    public const uint CF_PALETTE = 9;
    public const uint CF_PENDATA = 10;
    public const uint CF_RIFF = 11;
    public const uint CF_WAVE = 12;
    public const uint CF_UNICODETEXT = 13;
    public const uint CF_ENHMETAFILE = 14;
    public const uint CF_HDROP = 15;
    public const uint CF_LOCALE = 16;
    public const uint CF_DIBV5 = 17;

    private const int RetryCount = 10;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(20);

    public static uint GetClipboardSequenceNumberSafe() => GetClipboardSequenceNumber();

    public static string? GetClipboardFormatName(uint formatId)
    {
        var builder = new StringBuilder(256);
        var length = GetClipboardFormatNameW(formatId, builder, builder.Capacity);
        return length > 0 ? builder.ToString() : null;
    }

    public static void OpenClipboardOrThrow()
    {
        for (var attempt = 0; attempt < RetryCount; attempt++)
        {
            if (OpenClipboard(IntPtr.Zero))
            {
                return;
            }

            Thread.Sleep(RetryDelay);
        }

        throw new ClipboardException(
            $"Unable to open the clipboard. {new Win32Exception(Marshal.GetLastWin32Error()).Message}");
    }

    public static byte[] GetHGlobalBytes(uint formatId)
    {
        var handle = GetClipboardData(formatId);
        if (handle == IntPtr.Zero)
        {
            throw new ClipboardException(
                $"Clipboard format {ClipboardFormatNames.GetName(formatId)} could not be read.");
        }

        var size = GetGlobalSize(handle);
        if (size <= 0)
        {
            return [];
        }

        var pointer = GlobalLock(handle);
        if (pointer == IntPtr.Zero)
        {
            throw new ClipboardException(
                $"Clipboard format {ClipboardFormatNames.GetName(formatId)} could not be locked.");
        }

        try
        {
            var bytes = new byte[size];
            Marshal.Copy(pointer, bytes, 0, bytes.Length);
            return bytes;
        }
        finally
        {
            GlobalUnlock(handle);
        }
    }

    public static long GetHGlobalSize(uint formatId)
    {
        var handle = GetClipboardData(formatId);
        return handle == IntPtr.Zero ? 0 : GetGlobalSize(handle);
    }

    public static BitmapMetadata? TryGetBitmapMetadata()
    {
        var handle = GetClipboardData(CF_BITMAP);
        if (handle == IntPtr.Zero)
        {
            return null;
        }

        var bitmap = new BITMAP();
        var result = GetObjectW(handle, Marshal.SizeOf<BITMAP>(), ref bitmap);
        if (result == 0)
        {
            return null;
        }

        return new BitmapMetadata(bitmap.bmWidth, Math.Abs(bitmap.bmHeight), bitmap.bmBitsPixel);
    }

    public static ClipboardOwnerNativeInfo? TryGetClipboardOwnerInfo()
    {
        var owner = GetClipboardOwner();
        if (owner == IntPtr.Zero)
        {
            return null;
        }

        _ = GetWindowThreadProcessId(owner, out var processId);

        string? processPath = null;
        string? processName = null;
        try
        {
            using var process = Process.GetProcessById((int)processId);
            processName = $"{process.ProcessName}.exe";

            try
            {
                processPath = process.MainModule?.FileName;
                if (!string.IsNullOrWhiteSpace(processPath))
                {
                    processName = Path.GetFileName(processPath);
                }
            }
            catch
            {
                // MainModule access can fail for permission reasons.
            }
        }
        catch
        {
            // Process may already be gone.
        }

        return new ClipboardOwnerNativeInfo(
            FormatHandle(owner),
            GetWindowText(owner),
            processId == 0 ? null : processId,
            processName,
            processPath);
    }

    public static IReadOnlyList<string> GetDroppedFiles()
    {
        var handle = GetClipboardData(CF_HDROP);
        if (handle == IntPtr.Zero)
        {
            return [];
        }

        var fileCount = DragQueryFileW(handle, 0xFFFFFFFF, null, 0);
        var files = new List<string>((int)fileCount);
        for (uint index = 0; index < fileCount; index++)
        {
            var length = DragQueryFileW(handle, index, null, 0);
            var builder = new StringBuilder((int)length + 1);
            _ = DragQueryFileW(handle, index, builder, (uint)builder.Capacity);
            files.Add(builder.ToString());
        }

        return files;
    }

    public static int GetOemCodePage() => GetOEMCP();

    private static string? GetWindowText(IntPtr hwnd)
    {
        var length = GetWindowTextLengthW(hwnd);
        if (length <= 0)
        {
            return null;
        }

        var builder = new StringBuilder(length + 1);
        _ = GetWindowTextW(hwnd, builder, builder.Capacity);
        return builder.ToString();
    }

    private static long GetGlobalSize(IntPtr handle)
    {
        var size = GlobalSize(handle);
        return size == UIntPtr.Zero ? 0 : checked((long)size.ToUInt64());
    }

    private static string FormatHandle(IntPtr handle)
    {
        var value = unchecked((ulong)handle.ToInt64());
        return $"0x{value:X16}";
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool OpenClipboard(IntPtr hWndNewOwner);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool CloseClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    public static extern uint EnumClipboardFormats(uint format);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetClipboardFormatNameW(uint format, StringBuilder lpszFormatName, int cchMaxCount);

    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();

    [DllImport("user32.dll")]
    private static extern IntPtr GetClipboardOwner();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetClipboardData(uint uFormat);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalLock(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalUnlock(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern UIntPtr GlobalSize(IntPtr hMem);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint DragQueryFileW(IntPtr hDrop, uint iFile, StringBuilder? lpszFile, uint cch);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLengthW(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextW(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetObjectW(IntPtr h, int c, ref BITMAP pv);

    [DllImport("kernel32.dll")]
    private static extern int GetOEMCP();

    [StructLayout(LayoutKind.Sequential)]
    private struct BITMAP
    {
        public int bmType;
        public int bmWidth;
        public int bmHeight;
        public int bmWidthBytes;
        public ushort bmPlanes;
        public ushort bmBitsPixel;
        public IntPtr bmBits;
    }
}

internal sealed record BitmapMetadata(int Width, int Height, int BitsPerPixel);

internal sealed record ClipboardOwnerNativeInfo(
    string WindowHandle,
    string? WindowTitle,
    uint? ProcessId,
    string? ProcessName,
    string? ProcessPath);
