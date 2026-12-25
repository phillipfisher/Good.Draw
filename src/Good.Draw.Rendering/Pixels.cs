using System.Runtime.InteropServices;
using Good.Draw.Core;
using SkiaSharp;

namespace Good.Draw.Rendering;

/// <summary>Raw premultiplied RGBA pixels. All blending is integer arithmetic, so results are equal on every platform.</summary>
public static class Pixels
{
    public static SKImageInfo Info(int width, int height) => new(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);

    public static SKBitmap Create(int width, int height)
    {
        var bitmap = new SKBitmap();
        if (!bitmap.TryAllocPixels(Info(width, height)))
        {
            bitmap.Dispose();
            throw new InsufficientMemoryException("Not enough memory for the paper.");
        }

        Span(bitmap).Clear();
        return bitmap;
    }

    public static Span<uint> Span(SKBitmap bitmap) => MemoryMarshal.Cast<byte, uint>(bitmap.GetPixelSpan());

    public static uint Opaque(Rgb c) => c.R | ((uint)c.G << 8) | ((uint)c.B << 16) | 0xFF000000;

    public static uint Alpha(uint p) => p >> 24;

    /// <summary>x*y/255 rounded, exact for bytes.</summary>
    public static uint Mul(uint x, uint y)
    {
        var t = (x * y) + 128;
        return (t + (t >> 8)) >> 8;
    }

    /// <summary>Scales all four channels.</summary>
    public static uint Scale(uint p, uint k)
    {
        if (k == 255)
        {
            return p;
        }

        var rb = ((p & 0x00FF00FF) * k) + 0x00800080;
        rb = ((rb + ((rb >> 8) & 0x00FF00FF)) >> 8) & 0x00FF00FF;
        var ga = (((p >> 8) & 0x00FF00FF) * k) + 0x00800080;
        ga = (ga + ((ga >> 8) & 0x00FF00FF)) & 0xFF00FF00;
        return rb | ga;
    }

    /// <summary>Premultiplied source over destination.</summary>
    public static uint Over(uint source, uint destination)
    {
        var a = source >> 24;
        return a == 255 ? source : source == 0 ? destination : source + Scale(destination, 255 - a);
    }

    /// <summary>To straight alpha for PNG. <see cref="Premultiply"/> restores exactly the same value.</summary>
    public static uint Unpremultiply(uint p)
    {
        var a = p >> 24;
        if (a == 255 || a == 0)
        {
            return a == 0 ? 0 : p;
        }

        return U(p & 255) | (U((p >> 8) & 255) << 8) | (U((p >> 16) & 255) << 16) | (a << 24);

        uint U(uint c) => Math.Min(255, ((c * 255) + (a / 2)) / a);
    }

    public static uint Premultiply(uint p)
    {
        var a = p >> 24;
        return a == 255 ? p : Mul(p & 255, a) | (Mul((p >> 8) & 255, a) << 8) | (Mul((p >> 16) & 255, a) << 16) | (a << 24);
    }
}
