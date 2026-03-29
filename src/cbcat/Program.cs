using System.Text;

namespace Cbcat;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return CbcatApplication.Run(args, Console.Out, Console.Error);
    }
}

