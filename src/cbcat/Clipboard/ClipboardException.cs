namespace Cbcat.Clipboard;

internal sealed class ClipboardException : Exception
{
    public ClipboardException(string message)
        : base(message)
    {
    }
}

