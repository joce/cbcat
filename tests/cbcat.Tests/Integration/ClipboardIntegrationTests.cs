using System.Text.Json;
using FormsClipboard = System.Windows.Forms.Clipboard;
using System.Windows.Forms;
using Cbcat.Tests.TestSupport;

namespace Cbcat.Tests.Integration;

[Collection("Clipboard")]
public sealed class ClipboardIntegrationTests
{
    [Fact]
    public void Run_WithEmptyClipboard_EmitsEmptySnapshot()
    {
        var result = RunWithClipboard(static () => ClipboardNative.ClearClipboard());

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(string.Empty, result.Stderr);

        using var document = JsonDocument.Parse(result.Stdout);
        var clipboard = document.RootElement.GetProperty("clipboard");
        Assert.True(clipboard.GetProperty("isEmpty").GetBoolean());
        Assert.Equal(0, clipboard.GetProperty("formatCount").GetInt32());
        Assert.Empty(clipboard.GetProperty("formats").EnumerateArray());
    }

    [Fact]
    public void Run_WithUnicodeText_EmitsTextDump()
    {
        var result = RunWithClipboard(static () => FormsClipboard.SetText("hello clip", TextDataFormat.UnicodeText));

        Assert.Equal(0, result.ExitCode);
        using var document = JsonDocument.Parse(result.Stdout);
        var format = FindFormat(document.RootElement, "CF_UNICODETEXT");
        Assert.Equal("text", format.GetProperty("dump").GetProperty("type").GetString());
        Assert.Equal("hello clip", format.GetProperty("dump").GetProperty("text").GetString());
    }

    [Fact]
    public void Run_WithHtmlClipboard_PreservesParallelTextFormats()
    {
        const string ansiText = "hello html\r\n";
        const string unicodeText = "hello html\r\n";
        const string htmlFormat = "Version:1.0\r\nStartHTML:00000097\r\nEndHTML:00000126\r\n<html><body><p>hello html</p></body></html>";
        const string mimeHtml = "<meta charset=\"utf-8\"><p>hello html</p>";

        var result = RunWithClipboard(static () => ClipboardNative.SetHtmlClipboard(ansiText, unicodeText, htmlFormat, mimeHtml));

        Assert.Equal(0, result.ExitCode);
        using var document = JsonDocument.Parse(result.Stdout);
        Assert.Equal("text", FindFormat(document.RootElement, "CF_TEXT").GetProperty("dump").GetProperty("type").GetString());
        Assert.Equal("text", FindFormat(document.RootElement, "CF_UNICODETEXT").GetProperty("dump").GetProperty("type").GetString());
        Assert.Equal("text", FindFormat(document.RootElement, "HTML Format").GetProperty("dump").GetProperty("type").GetString());
        Assert.Equal("text", FindFormat(document.RootElement, "text/html").GetProperty("dump").GetProperty("type").GetString());
    }

    [Fact]
    public void Run_WithFileDrop_EmitsTextDump()
    {
        var result = RunWithClipboard(static () => ClipboardNative.SetFileDropClipboard(@"C:\temp\one.txt", @"C:\temp\two.png"));

        Assert.Equal(0, result.ExitCode);
        using var document = JsonDocument.Parse(result.Stdout);
        var format = FindFormat(document.RootElement, "CF_HDROP");
        Assert.Equal("text", format.GetProperty("dump").GetProperty("type").GetString());
        Assert.Equal("C:\\temp\\one.txt\r\nC:\\temp\\two.png", format.GetProperty("dump").GetProperty("text").GetString());
    }

    [Fact]
    public void Run_WithCustomBinary_OmitsPayloadByDefault()
    {
        var bytes = Enumerable.Range(0, 20).Select(static value => (byte)value).ToArray();
        var result = RunWithClipboard(() => ClipboardNative.SetCustomBinaryClipboard("cbcat/custom-binary", bytes));

        Assert.Equal(0, result.ExitCode);
        using var document = JsonDocument.Parse(result.Stdout);
        var format = FindFormat(document.RootElement, "cbcat/custom-binary");
        Assert.Equal("binary", format.GetProperty("dump").GetProperty("type").GetString());
        Assert.Equal("omitted", format.GetProperty("dump").GetProperty("content").GetProperty("state").GetString());
        Assert.NotEmpty(format.GetProperty("dump").GetProperty("preview").GetProperty("rows").EnumerateArray());
    }

    [Fact]
    public void Run_WithCustomBinary_Base64AndHexModes_IncludeFullPayload()
    {
        var bytes = Enumerable.Range(0, 20).Select(static value => (byte)value).ToArray();
        var base64Result = RunWithClipboard(() => ClipboardNative.SetCustomBinaryClipboard("cbcat/custom-binary", bytes), "-b");
        var hexResult = RunWithClipboard(() => ClipboardNative.SetCustomBinaryClipboard("cbcat/custom-binary", bytes), "--binary=hex");

        using var base64Document = JsonDocument.Parse(base64Result.Stdout);
        using var hexDocument = JsonDocument.Parse(hexResult.Stdout);

        var base64Format = FindFormat(base64Document.RootElement, "cbcat/custom-binary");
        Assert.Equal("base64", base64Format.GetProperty("dump").GetProperty("content").GetProperty("encoding").GetString());
        Assert.Equal(Convert.ToBase64String(bytes), base64Format.GetProperty("dump").GetProperty("content").GetProperty("dataBase64").GetString());

        var hexFormat = FindFormat(hexDocument.RootElement, "cbcat/custom-binary");
        Assert.Equal("hex-dump", hexFormat.GetProperty("dump").GetProperty("content").GetProperty("encoding").GetString());
        Assert.NotEmpty(hexFormat.GetProperty("dump").GetProperty("content").GetProperty("rows").EnumerateArray());
    }

    [Fact]
    public void Run_WithDibAndDibV5_EmitsBinaryDumps()
    {
        var result = RunWithClipboard(static () => ClipboardNative.SetDibClipboard(ClipboardImageData.CreateDib(), ClipboardImageData.CreateDibV5()), "-b");

        Assert.Equal(0, result.ExitCode);
        using var document = JsonDocument.Parse(result.Stdout);
        AssertBinaryDump(document.RootElement, "CF_DIB");
        AssertBinaryDump(document.RootElement, "CF_DIBV5");
    }

    private static void AssertBinaryDump(JsonElement root, string formatName)
    {
        var format = FindFormat(root, formatName);
        Assert.Equal("binary", format.GetProperty("dump").GetProperty("type").GetString());
        Assert.NotEmpty(format.GetProperty("dump").GetProperty("preview").GetProperty("rows").EnumerateArray());
        Assert.Equal("base64", format.GetProperty("dump").GetProperty("content").GetProperty("encoding").GetString());
    }

    private static ClipboardCommandResult RunWithClipboard(Action arrange, params string[] args)
    {
        return StaThreadRunner.Run(
            () =>
            {
                using var scope = ClipboardScope.Capture();
                ClipboardNative.ClearClipboard();
                arrange();

                using var stdout = new StringWriter();
                using var stderr = new StringWriter();
                var exitCode = CbcatApplication.Run(args, stdout, stderr);
                return new ClipboardCommandResult(exitCode, stdout.ToString(), stderr.ToString());
            });
    }

    private static JsonElement FindFormat(JsonElement root, string formatName)
    {
        foreach (var format in root.GetProperty("clipboard").GetProperty("formats").EnumerateArray())
        {
            if (string.Equals(format.GetProperty("formatName").GetString(), formatName, StringComparison.Ordinal))
            {
                return format;
            }
        }

        throw new Xunit.Sdk.XunitException($"Clipboard format '{formatName}' was not found.");
    }
}
