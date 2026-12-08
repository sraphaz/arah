using System.Text;
using Arah.Infrastructure.Media;
using Microsoft.Extensions.Options;
using Xunit;

namespace Arah.Tests.Infrastructure;

/// <summary>
/// Auditoria 08/12, B4: o upload confere os primeiros bytes do arquivo contra o tipo declarado pelo app.
/// </summary>
public sealed class MediaContentSniffingTests
{
    private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01 };
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D };
    private static readonly byte[] Webp = Encoding.ASCII.GetBytes("RIFF\0\0\0\0WEBPVP8 ");
    private static readonly byte[] Mp4 = { 0x00, 0x00, 0x00, 0x20, 0x66, 0x74, 0x79, 0x70, 0x69, 0x73, 0x6F, 0x6D };
    private static readonly byte[] Mp3Id3 = Encoding.ASCII.GetBytes("ID3\u0003\0\0\0\0\0\0\0\0");
    private static readonly byte[] Mp3Frame = { 0xFF, 0xFB, 0x90, 0x00, 0, 0, 0, 0, 0, 0, 0, 0 };
    private static readonly byte[] Wav = Encoding.ASCII.GetBytes("RIFF\0\0\0\0WAVEfmt ");
    private static readonly byte[] Ogg = Encoding.ASCII.GetBytes("OggS\0\u0002\0\0\0\0\0\0");
    private static readonly byte[] Html = Encoding.ASCII.GetBytes("<html><script>alert(1)</script></html>");

    public static IEnumerable<object[]> Matching() => new[]
    {
        new object[] { Jpeg, "image/jpeg" },
        new object[] { Png, "image/png" },
        new object[] { Webp, "image/webp" },
        new object[] { Mp4, "video/mp4" },
        new object[] { Mp4, "video/quicktime" },
        new object[] { Mp3Id3, "audio/mpeg" },
        new object[] { Mp3Frame, "audio/mp3" },
        new object[] { Wav, "audio/wav" },
        new object[] { Ogg, "audio/ogg" },
    };

    public static IEnumerable<object[]> Mismatching() => new[]
    {
        new object[] { Html, "image/jpeg" },
        new object[] { Png, "image/jpeg" },
        new object[] { Jpeg, "image/png" },
        new object[] { Wav, "image/webp" },
        new object[] { Html, "video/mp4" },
        new object[] { Jpeg, "audio/mpeg" },
        new object[] { Webp, "audio/wav" },
        new object[] { Html, "audio/ogg" },
        new object[] { Array.Empty<byte>(), "image/jpeg" },
    };

    [Theory]
    [MemberData(nameof(Matching))]
    public void DeclaredType_MatchingTheContent_IsAccepted(byte[] content, string mime) =>
        Assert.True(MediaValidator.MatchesSignature(content, mime));

    [Theory]
    [MemberData(nameof(Mismatching))]
    public void DeclaredType_NotMatchingTheContent_IsRejected(byte[] content, string mime) =>
        Assert.False(MediaValidator.MatchesSignature(content, mime));

    [Fact]
    public async Task Validator_RejectsHtmlDeclaredAsImage_AndKeepsTheStreamPosition()
    {
        var validator = new MediaValidator(Options.Create(new MediaStorageOptions()));

        using var html = new MemoryStream(Html);
        var rejected = await validator.ValidateAsync(html, "image/jpeg", Html.Length);
        Assert.False(rejected.IsValid);
        Assert.Contains(rejected.Errors, e => e.Contains("não corresponde", StringComparison.Ordinal));

        using var jpeg = new MemoryStream(Jpeg);
        var accepted = await validator.ValidateAsync(jpeg, "image/jpeg", Jpeg.Length);
        Assert.True(accepted.IsValid);
        Assert.Equal(0, jpeg.Position);
    }
}
