using SkiaSharp;
using SinirliCarsi.Domain.Exceptions;

namespace SinirliCarsi.Infrastructure.Services;

public static class ProductImageValidator
{
    public const int MaxBytes = 5_000_000;
    public const long MaxPixels = 16_000_000;

    public static byte[] Normalize(Stream input, long length)
    {
        if (length <= 0 || length > MaxBytes) throw new DomainException("Görsel en fazla 5 MB olabilir.");
        using var memory = new MemoryStream();
        var buffer = new byte[8192];
        int read;
        while ((read = input.Read(buffer, 0, buffer.Length)) != 0)
        {
            if (memory.Length + read > MaxBytes) throw new DomainException("Görsel en fazla 5 MB olabilir.");
            memory.Write(buffer, 0, read);
        }
        using var data = SKData.CreateCopy(memory.ToArray());
        using var codec = SKCodec.Create(data);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            throw new DomainException("Geçerli bir JPEG, PNG veya WebP görseli seçin.");
        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > MaxPixels || codec.FrameCount > 1)
            throw new DomainException("Görsel en fazla 16 megapiksel ve tek kare olmalıdır.");
        using var bitmap = new SKBitmap(info.Width, info.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
            throw new DomainException("Görsel içeriği okunamadı.");
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Webp, 85);
        if (encoded is null || encoded.Size > MaxBytes) throw new DomainException("Görsel dönüştürülemedi veya çok büyük.");
        return encoded.ToArray();
    }
}
