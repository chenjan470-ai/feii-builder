using Feii.Shared.Types;

namespace Feii.Shared.Types
{

    public enum BitmapPixelFormat
    {
        Bgra8888,
        Rgba8888,
        Rgb888,
        Gray8
    }

    public interface IBitmap : IDisposable
    {
        int Width { get; }
        int Height { get; }
        BitmapPixelFormat PixelFormat { get; }
        bool IsDisposed { get; }
        Color GetPixel(int x, int y);
        ReadOnlySpan<byte> GetPixelData();
        IBitmap CreateScaled(int targetWidth, int targetHeight);
    }
}
