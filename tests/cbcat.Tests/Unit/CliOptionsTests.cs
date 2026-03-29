using Cbcat.Cli;

namespace Cbcat.Tests.Unit;

public sealed class CliOptionsTests
{
    [Fact]
    public void Parse_EmptyArgs_UsesDefaultOptions()
    {
        var result = CliOptions.Parse([]);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Options);
        Assert.False(result.Options!.ShowHelp);
        Assert.False(result.Options.ShowVersion);
        Assert.Equal(BinaryOutputMode.None, result.Options.BinaryOutputMode);
    }

    [Fact]
    public void Parse_BinaryShortOption_UsesBase64()
    {
        var result = CliOptions.Parse(["-b"]);

        Assert.True(result.IsSuccess);
        Assert.Equal(BinaryOutputMode.Base64, result.Options!.BinaryOutputMode);
    }

    [Fact]
    public void Parse_BinaryHexOption_UsesHexDump()
    {
        var result = CliOptions.Parse(["--binary=hex"]);

        Assert.True(result.IsSuccess);
        Assert.Equal(BinaryOutputMode.HexDump, result.Options!.BinaryOutputMode);
    }

    [Fact]
    public void Parse_ConflictingBinaryOptions_ReturnsError()
    {
        var result = CliOptions.Parse(["-b", "--binary=hex"]);

        Assert.False(result.IsSuccess);
        Assert.Equal("Conflicting binary output options were supplied.", result.ErrorMessage);
    }

    [Fact]
    public void Parse_UnknownOption_ReturnsError()
    {
        var result = CliOptions.Parse(["--wat"]);

        Assert.False(result.IsSuccess);
        Assert.Equal("Unknown option: --wat", result.ErrorMessage);
    }
}
