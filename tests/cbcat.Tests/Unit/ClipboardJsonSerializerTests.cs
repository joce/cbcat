using Cbcat.Json;

namespace Cbcat.Tests.Unit;

public sealed class ClipboardJsonSerializerTests
{
    [Fact]
    public void Serialize_ProducesCompactCamelCaseJson()
    {
        var document = new ClipboardDocument(
            new ToolDto("cbcat", "0.1.0"),
            new ClipboardDto(
                new DateTime(2026, 3, 29, 20, 28, 11, DateTimeKind.Utc),
                42,
                false,
                1,
                null,
                [
                    new ClipboardFormatDto(
                        1,
                        13,
                        "CF_UNICODETEXT",
                        "Memory",
                        12,
                        new ClipboardDumpDto
                        {
                            Type = "text",
                            Text = "hello",
                        })
                ]));

        var json = ClipboardJsonSerializer.Serialize(document);

        Assert.DoesNotContain('\n', json);
        Assert.Contains("capturedAtUtc", json);
        Assert.Contains("formatCount", json);
        Assert.Contains("\"dump\":{\"type\":\"text\",\"text\":\"hello\"}", json);
        Assert.DoesNotContain("WindowTitle", json);
        Assert.DoesNotContain("\"kind\":", json);
        Assert.DoesNotContain("\"payload\":", json);
    }
}
