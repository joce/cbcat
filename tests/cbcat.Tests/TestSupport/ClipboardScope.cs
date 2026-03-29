using System.Windows.Forms;
using FormsClipboard = System.Windows.Forms.Clipboard;

namespace Cbcat.Tests.TestSupport;

internal sealed class ClipboardScope : IDisposable
{
    private readonly IDataObject? _snapshot;

    private ClipboardScope(IDataObject? snapshot)
    {
        _snapshot = snapshot;
    }

    public static ClipboardScope Capture()
    {
        IDataObject? snapshot = null;
        try
        {
            snapshot = FormsClipboard.GetDataObject();
        }
        catch
        {
            // Best-effort only.
        }

        return new ClipboardScope(snapshot);
    }

    public void Dispose()
    {
        try
        {
            if (_snapshot is null)
            {
                FormsClipboard.Clear();
            }
            else
            {
                FormsClipboard.SetDataObject(_snapshot, true);
            }
        }
        catch
        {
            // Best-effort only.
        }
    }
}
