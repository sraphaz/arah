using Arah.Application.Interfaces.Media;
using Arah.Infrastructure.Media;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace Arah.Infrastructure.Media;

/// <summary>
/// Serviço de processamento de mídias usando SkiaSharp (MIT) para imagens.
/// Substitui o ImageSharp, cujas versões sem vulnerabilidade exigem licença comercial no build.
/// </summary>
public sealed class LocalMediaProcessingService : IMediaProcessingService
{
    private const int DefaultQuality = 85;

    // Mitchell é o mais próximo do bicúbico que o ImageSharp usava por padrão.
    private static readonly SKSamplingOptions ResizeSampling = new(SKCubicResampler.Mitchell);

    private readonly MediaStorageOptions _options;

    public LocalMediaProcessingService(IOptions<MediaStorageOptions> options)
    {
        _options = options.Value;
    }

    public async Task<Stream> ResizeImageAsync(Stream stream, int maxWidth, int maxHeight, CancellationToken cancellationToken = default)
    {
        if (stream == null || !stream.CanRead)
        {
            throw new ArgumentException("Stream inválido.", nameof(stream));
        }

        var decoded = await DecodeAsync(stream, cancellationToken)
            ?? throw new InvalidOperationException("Não foi possível decodificar a imagem.");
        using var bitmap = decoded.Bitmap;
        if (decoded.IsAnimated)
        {
            return PassthroughAnimation(decoded, maxWidth, maxHeight, expectedMimeType: null);
        }

        var (newWidth, newHeight) = CalculateDimensions(bitmap.Width, bitmap.Height, maxWidth, maxHeight);
        var format = EncodableFormat(decoded.Format) ?? SKEncodedImageFormat.Jpeg;
        return Encode(bitmap, newWidth, newHeight, format, DefaultQuality);
    }

    public async Task<Stream> OptimizeImageAsync(Stream stream, string mimeType, CancellationToken cancellationToken = default)
    {
        if (stream == null || !stream.CanRead)
        {
            throw new ArgumentException("Stream inválido.", nameof(stream));
        }

        var decoded = await DecodeAsync(stream, cancellationToken)
            ?? throw new InvalidOperationException("Não foi possível decodificar a imagem.");
        using var bitmap = decoded.Bitmap;
        if (decoded.IsAnimated)
        {
            return PassthroughAnimation(
                decoded,
                _options.AutoResizeMaxWidthPx,
                _options.AutoResizeMaxHeightPx,
                mimeType);
        }

        var (newWidth, newHeight) = CalculateDimensions(
            bitmap.Width,
            bitmap.Height,
            _options.AutoResizeMaxWidthPx,
            _options.AutoResizeMaxHeightPx);

        var (format, quality) = FormatForMimeType(mimeType);
        return Encode(bitmap, newWidth, newHeight, format, quality);
    }

    public async Task<(int Width, int Height)?> GetImageDimensionsAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        if (stream == null || !stream.CanRead)
        {
            return null;
        }

        var decoded = await DecodeAsync(stream, cancellationToken);
        if (decoded == null)
        {
            return null;
        }

        using var bitmap = decoded.Bitmap;
        return (bitmap.Width, bitmap.Height);
    }

    public async Task<bool> ValidateImageAsync(Stream stream, string mimeType, CancellationToken cancellationToken = default)
    {
        if (stream == null || !stream.CanRead)
        {
            return false;
        }

        // Decodifica por inteiro (não só o cabeçalho) para recusar arquivos corrompidos.
        var decoded = await DecodeAsync(stream, cancellationToken);
        if (decoded == null)
        {
            return false;
        }

        using var bitmap = decoded.Bitmap;
        return bitmap.Width <= _options.MaxImageWidthPx && bitmap.Height <= _options.MaxImageHeightPx;
    }

    /// <param name="Bitmap">Pixels já em sRGB e na orientação de exibição (EXIF aplicado).</param>
    /// <param name="Source">Bytes originais (devolvidos sem alteração quando a imagem é animada).</param>
    /// <param name="IsAnimated">GIF/WebP com mais de um quadro.</param>
    private sealed record DecodedImage(SKBitmap Bitmap, SKEncodedImageFormat Format, byte[] Source, bool IsAnimated);

    /// <summary>
    /// Lê o stream inteiro e decodifica. Retorna null quando não é uma imagem suportada.
    /// Como o ImageSharp, tolera arquivos com dados finais incompletos.
    /// </summary>
    private static async Task<DecodedImage?> DecodeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length == 0)
        {
            return null;
        }

        var bytes = buffer.ToArray();
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        if (codec == null || codec.Info.Width <= 0 || codec.Info.Height <= 0)
        {
            return null;
        }

        // Converte para sRGB na decodificação (ex.: JPEG Display-P3): o arquivo
        // regravado não leva o perfil ICC, então os pixels precisam já estar em sRGB.
        using var srgb = SKColorSpace.CreateSrgb();
        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul, srgb);
        var raw = new SKBitmap(info);
        var result = codec.GetPixels(info, raw.GetPixels());
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            raw.Dispose();
            return null;
        }

        var oriented = ApplyOrigin(raw, codec.EncodedOrigin);
        if (!ReferenceEquals(oriented, raw))
        {
            raw.Dispose();
        }

        var animated = codec.FrameCount > 1 || IsAnimatedPng(bytes);
        return new DecodedImage(oriented, codec.EncodedFormat, bytes, animated);
    }

    /// <summary>
    /// Animações (GIF, WebP, APNG) voltam com os bytes originais, para não perder
    /// quadros. Só quando já cabem no limite e o formato real bate com o MIME
    /// declarado; fora disso o upload é recusado em vez de virar imagem parada.
    /// </summary>
    private static MemoryStream PassthroughAnimation(
        DecodedImage decoded,
        int maxWidth,
        int maxHeight,
        string? expectedMimeType)
    {
        if (decoded.Bitmap.Width > maxWidth || decoded.Bitmap.Height > maxHeight)
        {
            throw new NotSupportedException(
                $"Animação de {decoded.Bitmap.Width}x{decoded.Bitmap.Height} passa do limite de {maxWidth}x{maxHeight}; redimensionar animações não é suportado.");
        }

        if (expectedMimeType != null && MimeTypeFor(decoded.Format) is { } actual
            && !string.Equals(actual, expectedMimeType, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException(
                $"Animação {actual} enviada como {expectedMimeType}.");
        }

        return new MemoryStream(decoded.Source, writable: false);
    }

    private static string? MimeTypeFor(SKEncodedImageFormat format) => format switch
    {
        SKEncodedImageFormat.Gif => "image/gif",
        SKEncodedImageFormat.Webp => "image/webp",
        SKEncodedImageFormat.Png => "image/png",
        SKEncodedImageFormat.Jpeg => "image/jpeg",
        _ => null,
    };

    /// <summary>
    /// APNG: o codec PNG do Skia informa um quadro só, então procura o chunk
    /// <c>acTL</c>, que vem antes do primeiro <c>IDAT</c>.
    /// </summary>
    private static bool IsAnimatedPng(byte[] bytes)
    {
        ReadOnlySpan<byte> signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        if (bytes.Length < 8 || !bytes.AsSpan(0, 8).SequenceEqual(signature))
        {
            return false;
        }

        var offset = 8;
        while (offset + 8 <= bytes.Length)
        {
            var length = (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
            var type = System.Text.Encoding.ASCII.GetString(bytes, offset + 4, 4);
            if (type == "acTL")
            {
                return true;
            }

            if (type == "IDAT" || length < 0 || length > bytes.Length - offset - 12)
            {
                return false;
            }

            offset += 12 + length;
        }

        return false;
    }

    /// <summary>
    /// Aplica a orientação EXIF aos pixels. O arquivo regravado não leva os metadados
    /// EXIF, então sem isso fotos de celular ficariam deitadas ou de cabeça para baixo.
    /// </summary>
    private static SKBitmap ApplyOrigin(SKBitmap source, SKEncodedOrigin origin)
    {
        float w = source.Width;
        float h = source.Height;
        // x' = a·x + b·y + c ; y' = d·x + e·y + f
        (float a, float b, float c, float d, float e, float f, bool swap)? m = origin switch
        {
            SKEncodedOrigin.TopRight => (-1, 0, w, 0, 1, 0, false),
            SKEncodedOrigin.BottomRight => (-1, 0, w, 0, -1, h, false),
            SKEncodedOrigin.BottomLeft => (1, 0, 0, 0, -1, h, false),
            SKEncodedOrigin.LeftTop => (0, 1, 0, 1, 0, 0, true),
            SKEncodedOrigin.RightTop => (0, -1, h, 1, 0, 0, true),
            SKEncodedOrigin.RightBottom => (0, -1, h, -1, 0, w, true),
            SKEncodedOrigin.LeftBottom => (0, 1, 0, -1, 0, w, true),
            _ => null,
        };
        if (m is not { } t)
        {
            return source;
        }

        var info = t.swap
            ? new SKImageInfo(source.Height, source.Width, source.ColorType, source.AlphaType, source.ColorSpace)
            : source.Info;
        var target = new SKBitmap(info);
        using var canvas = new SKCanvas(target);
        canvas.SetMatrix(new SKMatrix(t.a, t.b, t.c, t.d, t.e, t.f, 0, 0, 1));
        canvas.DrawBitmap(source, 0, 0);
        canvas.Flush();
        return target;
    }

    private static MemoryStream Encode(SKBitmap source, int width, int height, SKEncodedImageFormat format, int quality)
    {
        SKBitmap? resized = null;
        try
        {
            var target = source;
            if (width < source.Width || height < source.Height)
            {
                resized = source.Resize(new SKImageInfo(width, height, source.ColorType, source.AlphaType), ResizeSampling)
                    ?? throw new InvalidOperationException("Falha ao redimensionar a imagem.");
                target = resized;
            }

            using var pixmap = target.PeekPixels();
            using var encoded = format switch
            {
                // zlib 9: compressão máxima, como o BestCompression do ImageSharp.
                SKEncodedImageFormat.Png => pixmap.Encode(new SKPngEncoderOptions(SKPngEncoderFilterFlags.AllFilters, 9)),
                SKEncodedImageFormat.Webp => pixmap.Encode(new SKWebpEncoderOptions(SKWebpEncoderCompression.Lossy, quality)),
                _ => pixmap.Encode(new SKJpegEncoderOptions(quality, SKJpegEncoderDownsample.Downsample420, SKJpegEncoderAlphaOption.Ignore)),
            } ?? throw new InvalidOperationException($"Falha ao codificar a imagem como {format}.");

            var output = new MemoryStream();
            encoded.SaveTo(output);
            output.Position = 0;
            return output;
        }
        finally
        {
            resized?.Dispose();
        }
    }

    private static (int Width, int Height) CalculateDimensions(int originalWidth, int originalHeight, int maxWidth, int maxHeight)
    {
        if (originalWidth <= maxWidth && originalHeight <= maxHeight)
        {
            return (originalWidth, originalHeight);
        }

        var ratioX = (double)maxWidth / originalWidth;
        var ratioY = (double)maxHeight / originalHeight;
        var ratio = Math.Min(ratioX, ratioY);

        return (Math.Max(1, (int)(originalWidth * ratio)), Math.Max(1, (int)(originalHeight * ratio)));
    }

    /// <summary>Formatos que o Skia sabe gravar; os demais (GIF, BMP...) caem para JPEG, como antes.</summary>
    private static SKEncodedImageFormat? EncodableFormat(SKEncodedImageFormat format) => format switch
    {
        SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp => format,
        _ => null,
    };

    private static (SKEncodedImageFormat Format, int Quality) FormatForMimeType(string mimeType)
    {
        return mimeType.ToLowerInvariant() switch
        {
            "image/png" => (SKEncodedImageFormat.Png, 100), // qualidade ignorada no PNG
            "image/webp" => (SKEncodedImageFormat.Webp, DefaultQuality),
            _ => (SKEncodedImageFormat.Jpeg, DefaultQuality),
        };
    }
}
