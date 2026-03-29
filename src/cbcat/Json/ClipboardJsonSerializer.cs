using System.Text.Json;

namespace Cbcat.Json;

internal static class ClipboardJsonSerializer
{
    private static readonly JsonSerializerOptions Options =
        new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
        };

    public static string Serialize(ClipboardDocument document) =>
        JsonSerializer.Serialize(document, Options);
}

