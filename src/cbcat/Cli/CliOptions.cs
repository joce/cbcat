namespace Cbcat.Cli;

internal sealed record CliOptions(bool ShowHelp, bool ShowVersion, BinaryOutputMode BinaryOutputMode)
{
    public static CliParseResult Parse(string[] args)
    {
        var showHelp = false;
        var showVersion = false;
        var binaryOutputMode = BinaryOutputMode.None;

        foreach (var arg in args)
        {
            switch (arg)
            {
                case "--help":
                case "-h":
                case "/?":
                    showHelp = true;
                    continue;

                case "--version":
                case "-v":
                    showVersion = true;
                    continue;

                case "-b":
                case "--binary":
                    if (!TrySetBinaryOutputMode(ref binaryOutputMode, BinaryOutputMode.Base64, out var binaryError))
                    {
                        return CliParseResult.Error(binaryError!);
                    }

                    continue;
            }

            if (arg.StartsWith("--binary=", StringComparison.Ordinal))
            {
                var value = arg["--binary=".Length..];
                if (!TryParseBinaryMode(value, out var requestedMode))
                {
                    return CliParseResult.Error(
                        $"Unsupported binary format '{value}'. Expected 'base64' or 'hex'.");
                }

                if (!TrySetBinaryOutputMode(ref binaryOutputMode, requestedMode, out var conflictError))
                {
                    return CliParseResult.Error(conflictError!);
                }

                continue;
            }

            return CliParseResult.Error($"Unknown option: {arg}");
        }

        return CliParseResult.Success(new CliOptions(showHelp, showVersion, binaryOutputMode));
    }

    private static bool TryParseBinaryMode(string value, out BinaryOutputMode mode)
    {
        switch (value.ToLowerInvariant())
        {
            case "base64":
                mode = BinaryOutputMode.Base64;
                return true;

            case "hex":
                mode = BinaryOutputMode.HexDump;
                return true;

            default:
                mode = BinaryOutputMode.None;
                return false;
        }
    }

    private static bool TrySetBinaryOutputMode(
        ref BinaryOutputMode currentMode,
        BinaryOutputMode requestedMode,
        out string? error)
    {
        if (currentMode == BinaryOutputMode.None || currentMode == requestedMode)
        {
            currentMode = requestedMode;
            error = null;
            return true;
        }

        error = "Conflicting binary output options were supplied.";
        return false;
    }
}

internal sealed record CliParseResult(CliOptions? Options, string? ErrorMessage)
{
    public bool IsSuccess => ErrorMessage is null;

    public static CliParseResult Success(CliOptions options) => new(options, null);

    public static CliParseResult Error(string message) => new(null, message);
}

