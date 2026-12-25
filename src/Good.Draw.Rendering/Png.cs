using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Good.Draw.Core;
using SkiaSharp;

namespace Good.Draw.Rendering;

/// <summary>PNG files with exact pixels, no color management and no metadata.</summary>
public static class Png
{
    public const int MaxBytes = 16 * 1024 * 1024;
    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Straight-alpha PNG of premultiplied pixels.</summary>
    public static byte[] Encode(SKBitmap bitmap, int level = 4)
    {
        var straight = MemoryMarshal.AsBytes<uint>(Array.ConvertAll(Pixels.Span(bitmap).ToArray(), Pixels.Unpremultiply)).ToArray();
        return Encode(straight, new SKImageInfo(bitmap.Width, bitmap.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul), level);
    }

    /// <summary>RGB PNG of an opaque image.</summary>
    public static byte[] EncodeOpaque(SKBitmap bitmap, int level = 4) =>
        Encode(bitmap.GetPixelSpan().ToArray(), new SKImageInfo(bitmap.Width, bitmap.Height, SKColorType.Rgba8888, SKAlphaType.Opaque), level);

    /// <summary>Region IDs as exact RGB values, red being the high byte.</summary>
    public static byte[] EncodeRegions(ushort[] ids, int width, int height)
    {
        var pixels = Array.ConvertAll(ids, id => (uint)((id & 0xFF) << 16) | (uint)(id >> 8 << 8) | 0xFF000000);
        return Encode(MemoryMarshal.AsBytes<uint>(pixels).ToArray(), new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Opaque), 9);
    }

    /// <summary>Width and height from the header, checked before anything is allocated.</summary>
    public static (int Width, int Height) Measure(ReadOnlySpan<byte> png)
    {
        if (png.Length is < 33 or > MaxBytes || !png[..8].SequenceEqual(Signature) || !png.Slice(12, 4).SequenceEqual("IHDR"u8))
        {
            throw new InvalidDataException("Not a supported PNG.");
        }

        return (BinaryPrimitives.ReadInt32BigEndian(png[16..]), BinaryPrimitives.ReadInt32BigEndian(png[20..]));
    }

    /// <summary>Decodes to premultiplied RGBA after checking the exact size.</summary>
    public static SKBitmap Decode(byte[] png, int width, int height)
    {
        var bitmap = DecodeRaw(png, width, height);
        foreach (ref var p in Pixels.Span(bitmap))
        {
            p = Pixels.Premultiply(p);
        }

        return bitmap;
    }

    public static ushort[] DecodeRegions(byte[] png, int width, int height)
    {
        using var bitmap = DecodeRaw(png, width, height);
        var ids = new ushort[width * height];
        var source = Pixels.Span(bitmap);
        for (var i = 0; i < ids.Length; i++)
        {
            var p = source[i];
            var id = ((p & 0xFF) << 16) | (p & 0xFF00) | ((p >> 16) & 0xFF);
            if (id > RegionLabel.MaxRegions || p >> 24 != 255)
            {
                throw new InvalidDataException("Invalid region map.");
            }

            ids[i] = (ushort)id;
        }

        return ids;
    }

    private static SKBitmap DecodeRaw(byte[] png, int width, int height)
    {
        if (Measure(png) != (width, height))
        {
            throw new InvalidDataException("The picture has the wrong size.");
        }

        // The label says premultiplied, but the bytes are read as straight alpha and converted exactly by the caller.
        var bitmap = Pixels.Create(width, height);
        try
        {
            using var data = SKData.CreateCopy(png);
            using var codec = SKCodec.Create(data);
            var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
            if (codec is null || codec.EncodedFormat != SKEncodedImageFormat.Png || codec.GetPixels(info, bitmap.GetPixels()) != SKCodecResult.Success)
            {
                throw new InvalidDataException("The picture is damaged.");
            }

            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    private static unsafe byte[] Encode(byte[] pixels, SKImageInfo info, int level)
    {
        fixed (byte* p = pixels)
        {
            using var map = new SKPixmap(info, (IntPtr)p);
            using var data = map.Encode(new SKPngEncoderOptions(SKPngEncoderFilterFlags.AllFilters, level)) ?? throw new InvalidDataException("The picture could not be encoded.");
            return data.ToArray();
        }
    }
}
