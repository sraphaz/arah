using Arah.Application.Interfaces.Media;
using Arah.Infrastructure.Media;
using Microsoft.Extensions.Options;

namespace Arah.Infrastructure.Media;

/// <summary>
/// Validador de mídias implementando validações de tipo MIME, tamanho e formato.
/// </summary>
public sealed class MediaValidator : IMediaValidator
{
    private readonly MediaStorageOptions _options;

    public MediaValidator(IOptions<MediaStorageOptions> options)
    {
        _options = options.Value;
    }

    public Task<MediaValidationResult> ValidateAsync(Stream stream, string mimeType, long sizeBytes, CancellationToken cancellationToken = default)
    {
        var errors = new List<string>();

        // Validação de tipo MIME
        if (!IsAllowedMimeType(mimeType))
        {
            errors.Add($"Tipo MIME '{mimeType}' não é permitido.");
            return Task.FromResult(MediaValidationResult.Failure(errors.ToArray()));
        }

        // Validação de tamanho
        var maxSize = GetMaxSizeForMimeType(mimeType);
        if (sizeBytes > maxSize)
        {
            var maxSizeMB = maxSize / (1024.0 * 1024.0);
            errors.Add($"Arquivo excede o tamanho máximo permitido de {maxSizeMB:F1}MB.");
            return Task.FromResult(MediaValidationResult.Failure(errors.ToArray()));
        }

        // Validação básica de tamanho de stream (se possível)
        if (stream.CanSeek && stream.Length != sizeBytes)
        {
            errors.Add("Tamanho do arquivo não corresponde ao tamanho informado.");
            return Task.FromResult(MediaValidationResult.Failure(errors.ToArray()));
        }

        // O conteúdo precisa ser do tipo declarado (auditoria 08/12, B4): os primeiros bytes são conferidos,
        // para um HTML ou executável não ser guardado e servido como imagem.
        if (stream.CanSeek && !MatchesSignature(stream, mimeType))
        {
            errors.Add($"O conteúdo do arquivo não corresponde ao tipo '{mimeType}'.");
            return Task.FromResult(MediaValidationResult.Failure(errors.ToArray()));
        }

        return Task.FromResult(MediaValidationResult.Success());
    }

    /// <summary>Assinatura (magic bytes) do formato declarado. A posição do stream volta ao início.</summary>
    public static bool MatchesSignature(Stream stream, string mimeType)
    {
        var header = new byte[12];
        var start = stream.Position;
        stream.Position = 0;
        var read = 0;
        while (read < header.Length)
        {
            var n = stream.Read(header, read, header.Length - read);
            if (n == 0) break;
            read += n;
        }

        stream.Position = start;
        return MatchesSignature(header.AsSpan(0, read), mimeType);
    }

    private static bool At(ReadOnlySpan<byte> h, int offset, string ascii)
    {
        if (h.Length < offset + ascii.Length) return false;
        for (var i = 0; i < ascii.Length; i++)
        {
            if (h[offset + i] != (byte)ascii[i]) return false;
        }

        return true;
    }

    public static bool MatchesSignature(ReadOnlySpan<byte> h, string mimeType)
    {
        switch (mimeType.Trim().ToLowerInvariant())
        {
            case "image/jpeg":
                return h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF;
            case "image/png":
                return h.Length >= 8 && h[0] == 0x89 && At(h, 1, "PNG") && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A;
            case "image/webp":
                return At(h, 0, "RIFF") && At(h, 8, "WEBP");
            case "video/mp4":
            case "video/quicktime":
                // ISO BMFF / QuickTime: tamanho do box e o tipo dele nos bytes 4..7.
                return At(h, 4, "ftyp") || At(h, 4, "moov") || At(h, 4, "mdat") || At(h, 4, "wide") || At(h, 4, "free") || At(h, 4, "skip");
            case "audio/mpeg":
            case "audio/mp3":
                return At(h, 0, "ID3") || (h.Length >= 2 && h[0] == 0xFF && (h[1] & 0xE0) == 0xE0);
            case "audio/wav":
            case "audio/x-wav":
                return At(h, 0, "RIFF") && At(h, 8, "WAVE");
            case "audio/ogg":
            case "audio/vorbis":
                return At(h, 0, "OggS");
            default:
                // Tipo aceito por configuração sem assinatura conhecida aqui: não bloqueia.
                return true;
        }
    }

    private bool IsAllowedMimeType(string mimeType)
    {
        return _options.AllowedImageMimeTypes.Contains(mimeType, StringComparer.OrdinalIgnoreCase) ||
               _options.AllowedVideoMimeTypes.Contains(mimeType, StringComparer.OrdinalIgnoreCase) ||
               _options.AllowedAudioMimeTypes.Contains(mimeType, StringComparer.OrdinalIgnoreCase);
    }

    private long GetMaxSizeForMimeType(string mimeType)
    {
        if (_options.AllowedImageMimeTypes.Contains(mimeType, StringComparer.OrdinalIgnoreCase))
        {
            return _options.MaxImageSizeBytes;
        }

        if (_options.AllowedVideoMimeTypes.Contains(mimeType, StringComparer.OrdinalIgnoreCase))
        {
            return _options.MaxVideoSizeBytes;
        }

        if (_options.AllowedAudioMimeTypes.Contains(mimeType, StringComparer.OrdinalIgnoreCase))
        {
            return _options.MaxAudioSizeBytes;
        }

        // Tipo não reconhecido - retorna limite conservador
        return _options.MaxImageSizeBytes;
    }
}