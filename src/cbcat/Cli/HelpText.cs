namespace Cbcat.Cli;

internal static class HelpText
{
    public static string Value =>
        """
        Usage: cbcat [options]

        Dump the current Windows clipboard contents as JSON.

        Options:
          -b             Include full binary dumps using base64 encoding.
              --binary   Include full binary dumps using base64 encoding.
              --binary=<format>
                         Include full binary dumps using the selected encoding.
                         Supported values: base64, hex.
              --help     Show help and exit.
              --version  Show version and exit.
        """;
}
