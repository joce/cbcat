using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using Cbcat.Clipboard;

namespace Cbcat.Tests.TestSupport;

internal static class ClipboardNative
{
    private const uint GmemMoveable = 0x0002;
    private const int RetryCount = 10;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(20);

    public static void ClearClipboard()
    {
        OpenAndPopulate(static () => { });
    }

    public static void SetHtmlClipboard(string ansiText, string unicodeText, string htmlFormat, string mimeHtml)
    {
        OpenAndPopulate(
            () =>
            {
                SetClipboardBytes(ClipboardInterop.CF_TEXT, Encoding.Default.GetBytes(ansiText + '\0'));
                SetClipboardBytes(ClipboardInterop.CF_UNICODETEXT, Encoding.Unicode.GetBytes(unicodeText + '\0'));
                SetRegisteredClipboardBytes("HTML Format", Encoding.UTF8.GetBytes(htmlFormat + '\0'));
                SetRegisteredClipboardBytes("text/html", Encoding.UTF8.GetBytes(mimeHtml + '\0'));
            });
    }

    public static void SetCustomBinaryClipboard(string formatName, byte[] bytes)
    {
        OpenAndPopulate(() => SetRegisteredClipboardBytes(formatName, bytes));
    }

    public static void SetFileDropClipboard(params string[] paths)
    {
        OpenAndPopulate(() => SetClipboardBytes(ClipboardInterop.CF_HDROP, BuildFileDropBytes(paths)));
    }

    public static void SetDibClipboard(byte[] dibBytes, byte[] dibV5Bytes)
    {
        OpenAndPopulate(
            () =>
            {
                SetClipboardBytes(ClipboardInterop.CF_DIB, dibBytes);
                SetClipboardBytes(ClipboardInterop.CF_DIBV5, dibV5Bytes);
            });
    }

    private static void OpenAndPopulate(Action callback)
    {
        if (!TryOpenClipboard())
        {
            throw new InvalidOperationException("Unable to open the clipboard for test setup.");
        }

        try
        {
            if (!EmptyClipboard())
            {
                throw new InvalidOperationException("Unable to empty the clipboard for test setup.");
            }

            callback();
        }
        finally
        {
            _ = CloseClipboard();
        }
    }

    private static bool TryOpenClipboard()
    {
        for (var attempt = 0; attempt < RetryCount; attempt++)
        {
            if (OpenClipboard(IntPtr.Zero))
            {
                return true;
            }

            Thread.Sleep(RetryDelay);
        }

        return false;
    }

    private static void SetRegisteredClipboardBytes(string formatName, byte[] bytes)
    {
        var formatId = RegisterClipboardFormatW(formatName);
        if (formatId == 0)
        {
            throw new InvalidOperationException($"Unable to register clipboard format '{formatName}'.");
        }

        SetClipboardBytes(formatId, bytes);
    }

    private static void SetClipboardBytes(uint formatId, byte[] bytes)
    {
        var memory = GlobalAlloc(GmemMoveable, (UIntPtr)bytes.Length);
        if (memory == IntPtr.Zero)
        {
            throw new OutOfMemoryException();
        }

        var pointer = GlobalLock(memory);
        if (pointer == IntPtr.Zero)
        {
            _ = GlobalFree(memory);
            throw new InvalidOperationException("Unable to lock global memory for clipboard test setup.");
        }

        try
        {
            Marshal.Copy(bytes, 0, pointer, bytes.Length);
        }
        finally
        {
            _ = GlobalUnlock(memory);
        }

        if (SetClipboardData(formatId, memory) == IntPtr.Zero)
        {
            _ = GlobalFree(memory);
            throw new InvalidOperationException($"Unable to set clipboard format {formatId} for test setup.");
        }
    }

    private static byte[] BuildFileDropBytes(IReadOnlyList<string> paths)
    {
        const int headerSize = 20;
        var pathData = string.Join('\0', paths) + "\0\0";
        var pathBytes = Encoding.Unicode.GetBytes(pathData);
        var bytes = new byte[headerSize + pathBytes.Length];

        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(0, 4), headerSize);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(16, 4), 1);
        pathBytes.CopyTo(bytes, headerSize);
        return bytes;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool OpenClipboard(IntPtr hWndNewOwner);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint RegisterClipboardFormatW(string lpszFormat);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalFree(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalLock(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalUnlock(IntPtr hMem);
}
