namespace MouseOdometer.Core;

/// <summary>A cursor position in physical screen pixels (virtual-desktop coordinates).</summary>
public readonly record struct PixelPoint(int X, int Y);

/// <summary>A screen rectangle in physical pixels. Right and Bottom are exclusive, as in Win32 RECT.</summary>
public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom)
{
    public bool IsEmpty => Right <= Left || Bottom <= Top;

    public int Width => Right - Left;

    public int Height => Bottom - Top;

    /// <summary>Moves a point onto the nearest pixel inside this rectangle.</summary>
    public PixelPoint Clamp(PixelPoint point) => IsEmpty
        ? point
        : new PixelPoint(
            Math.Clamp(point.X, Left, Right - 1),
            Math.Clamp(point.Y, Top, Bottom - 1));
}

/// <summary>What the odometer needs to know about the monitor under a point.</summary>
/// <param name="Bounds">The monitor's area in physical pixels.</param>
/// <param name="DpiX">Physical pixels per inch across the screen.</param>
/// <param name="DpiY">Physical pixels per inch down the screen.</param>
public readonly record struct DisplayMetrics(PixelRect Bounds, double DpiX, double DpiY)
{
    public const double FallbackDpi = 96.0;
}

/// <summary>Looks up the monitor nearest to a screen point. Implemented with Win32 calls in the app.</summary>
public interface IDisplayInfo
{
    DisplayMetrics GetDisplayAt(PixelPoint point);
}
