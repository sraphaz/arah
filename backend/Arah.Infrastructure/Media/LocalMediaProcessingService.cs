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

    private sealed record DecodedImage(SKBitmap Bitmap, SKEncodedImageFormat Format);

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

        using var data = SKData.CreateCopy(buffer.ToArray());
        using var codec = SKCodec.Create(data);
        if (codec == null || codec.Info.Width <= 0 || codec.Info.Height <= 0)
        {
            return null;
        }

        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var bitmap = new SKBitmap(info);
        var result = codec.GetPixels(info, bitmap.GetPixels());
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            bitmap.Dispose();
            return null;
        }

        return new DecodedImage(bitmap, codec.EncodedFormat);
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

            using var image = SKImage.FromBitmap(target);
            using var encoded = image.Encode(format, quality)
                ?? throw new InvalidOperationException($"Falha ao codificar a imagem como {format}.");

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
            "image/png" => (SKEncodedImageFormat.Png, 100),
            "image/webp" => (SKEncodedImageFormat.Webp, DefaultQuality),
            _ => (SKEncodedImageFormat.Jpeg, DefaultQuality),
        };
    }
}
