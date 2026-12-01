using System.Text;
using VideoMetadataEditor.Services;
using Xunit;
using O = VideoMetadataEditor.Services.DownloadVerifier.Outcome;

namespace VideoMetadataEditor.Tests;

/// <summary>Build 184: downloaded tools are checked against the publisher's SHA-256.</summary>
public class Build184Tests
{
    private const string Abc = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"; // sha256("abc")
    private const string Other = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";

    [Fact]
    public void Sha256Hex_IsLowerCaseHex() =>
        Assert.Equal(Abc, DownloadVerifier.Sha256Hex(Encoding.ASCII.GetBytes("abc")));

    [Theory]
    [InlineData("sha256:" + Abc)]                                   // GitHub API digest
    [InlineData(Abc)]                                               // gyan.dev .sha256 (hash only)
    [InlineData(Abc + "  mkvtoolnix-64-bit-96.0.7z\n")]             // MKVToolNix .sha256
    [InlineData("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD")]
    public void Parse_KnownFormats(string text) =>
        Assert.Equal(Abc, DownloadVerifier.ParseSha256(text));

    [Fact]
    public void Parse_ChecksumList_PicksTheLineForTheFile()
    {
        var list = $"{Other}  ffmpeg-master-latest-win64-gpl-shared.zip\n{Abc}  ffmpeg-master-latest-win64-gpl.zip\n";
        Assert.Equal(Abc, DownloadVerifier.ParseSha256(list, "ffmpeg-master-latest-win64-gpl.zip"));
        // Several hashes and no line for the file: don't guess.
        Assert.Null(DownloadVerifier.ParseSha256(list, "something-else.zip"));
        Assert.Null(DownloadVerifier.ParseSha256(list));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("<html>404 Not Found</html>")]
    [InlineData("sha256:1234")]
    public void Parse_NoUsableHash_IsNull(string? text) =>
        Assert.Null(DownloadVerifier.ParseSha256(text));

    [Fact]
    public void Check_Outcomes()
    {
        Assert.Equal(O.Verified,   DownloadVerifier.Check(Abc, Abc, "test"));
        Assert.Equal(O.Verified,   DownloadVerifier.Check(Abc.ToUpperInvariant(), Abc, "test"));
        Assert.Equal(O.Mismatch,   DownloadVerifier.Check(Other, Abc, "test"));
        Assert.Equal(O.NoChecksum, DownloadVerifier.Check(null, Abc, "test"));
    }
}
