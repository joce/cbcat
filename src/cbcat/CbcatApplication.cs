using System.Text;
using Cbcat.Cli;
using Cbcat.Clipboard;
using Cbcat.Json;

namespace Cbcat;

internal static class CbcatApplication
{
    public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        var parseResult = CliOptions.Parse(args);
        if (!parseResult.IsSuccess)
        {
            stderr.WriteLine(parseResult.ErrorMessage);
            stderr.WriteLine();
            stderr.Write(HelpText.Value);
            return 1;
        }

        var options = parseResult.Options!;
        if (options.ShowHelp)
        {
            stdout.Write(HelpText.Value);
            return 0;
        }

        if (options.ShowVersion)
        {
            stdout.WriteLine(VersionInfo.GetDisplayVersion(typeof(Program).Assembly));
            return 0;
        }

        try
        {
            var document = ClipboardSnapshotService.Capture(options.BinaryOutputMode, typeof(Program).Assembly);
            stdout.WriteLine(ClipboardJsonSerializer.Serialize(document));
            return 0;
        }
        catch (ClipboardException ex)
        {
            stderr.WriteLine(ex.Message);
            return 2;
        }
        catch (Exception ex)
        {
            stderr.WriteLine($"Unexpected error: {ex.Message}");
            return 3;
        }
    }
}
