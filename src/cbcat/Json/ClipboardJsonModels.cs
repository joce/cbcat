using System.Text.Json.Serialization;

namespace Cbcat.Json;

internal sealed record ClipboardDocument(ToolDto Tool, ClipboardDto Clipboard);

internal sealed record ToolDto(string Name, string Version);

internal sealed record ClipboardDto(
    DateTime CapturedAtUtc,
    uint SequenceNumber,
    bool IsEmpty,
    int FormatCount,
    ClipboardOwnerDto? Owner,
    IReadOnlyList<ClipboardFormatDto> Formats);

internal sealed record ClipboardOwnerDto(
    string WindowHandle,
    string? WindowTitle,
    uint? ProcessId,
    string? ProcessName,
    string? ProcessPath)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? WindowTitle { get; init; } = WindowTitle;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public uint? ProcessId { get; init; } = ProcessId;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ProcessName { get; init; } = ProcessName;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ProcessPath { get; init; } = ProcessPath;
}

internal sealed record ClipboardFormatDto(
    int Index,
    uint FormatId,
    string FormatName,
    string HandleType,
    long SizeBytes,
    ClipboardDumpDto Dump);

internal sealed class ClipboardDumpDto
{
    public required string Type { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public HexDumpDto? Preview { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public BinaryContentDto? Content { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Message { get; init; }
}

internal sealed record HexDumpDto(string Format, int BytesPerRow, IReadOnlyList<HexDumpRowDto> Rows);

internal sealed record HexDumpRowDto(int Offset, string OffsetHex, string Hex, string Ascii);

internal sealed class BinaryContentDto
{
    public required string State { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Message { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Encoding { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DataBase64 { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? BytesPerRow { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<HexDumpRowDto>? Rows { get; init; }
}
