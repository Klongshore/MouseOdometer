using MouseOdometer.Core;
using static MouseOdometer.App.NativeMethods;

namespace MouseOdometer.App;

/// <summary>
/// Finds the monitor under a point and its real pixels-per-inch. "Raw" DPI comes from the size the
/// monitor reports about itself (EDID), so it reflects the physical screen rather than the Windows
/// scaling setting. Monitors that report nothing sensible fall back to 96 DPI.
/// </summary>
internal sealed class Win32DisplayInfo : IDisplayInfo
{
    private readonly Dictionary<nint, DisplayMetrics> _cache = new();

    public DisplayMetrics GetDisplayAt(PixelPoint point)
    {
        var monitor = MonitorFromPoint(new POINT { X = point.X, Y = point.Y }, MONITOR_DEFAULTTONEAREST);
        if (_cache.TryGetValue(monitor, out var cached))
        {
            return cached;
        }

        var metrics = Describe(monitor);
        _cache[monitor] = metrics;
        return metrics;
    }

    /// <summary>Call when monitors are added, removed, moved or change resolution.</summary>
    public void Invalidate() => _cache.Clear();

    /// <summary>The area of every connected monitor, exactly as <see cref="GetDisplayAt"/> reports it.</summary>
    public IReadOnlyList<PixelRect> ConnectedBounds() => Screen.AllScreens
        .Select(screen => GetDisplayAt(CenterOf(screen)).Bounds)
        .Where(bounds => !bounds.IsEmpty)
        .Distinct()
        .ToList();

    /// <summary>One line per monitor, for the About box.</summary>
    public IEnumerable<string> DescribeAll()
    {
        foreach (var screen in Screen.AllScreens)
        {
            var m = GetDisplayAt(CenterOf(screen));
            yield return $"{screen.DeviceName.TrimStart('\\', '.')}: {screen.Bounds.Width}×{screen.Bounds.Height} px, " +
                         $"{m.DpiX:0}×{m.DpiY:0} pixels per inch";
        }
    }

    private static PixelPoint CenterOf(Screen screen) => new(
        screen.Bounds.Left + screen.Bounds.Width / 2,
        screen.Bounds.Top + screen.Bounds.Height / 2);

    private static DisplayMetrics Describe(nint monitor)
    {
        var info = new MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<MONITORINFO>() };
        var bounds = GetMonitorInfo(monitor, ref info)
            ? new PixelRect(info.rcMonitor.Left, info.rcMonitor.Top, info.rcMonitor.Right, info.rcMonitor.Bottom)
            : default;

        double dpiX = DisplayMetrics.FallbackDpi, dpiY = DisplayMetrics.FallbackDpi;
        try
        {
            if (GetDpiForMonitor(monitor, MDT_RAW_DPI, out var rawX, out var rawY) == 0 && IsSane(rawX) && IsSane(rawY))
            {
                dpiX = rawX;
                dpiY = rawY;
            }
        }
        catch (DllNotFoundException)
        {
            // shcore.dll is missing only on very old Windows; keep the fallback.
        }
        catch (EntryPointNotFoundException)
        {
        }

        return new DisplayMetrics(bounds, dpiX, dpiY);
    }

    private static bool IsSane(uint dpi) => dpi is >= 50 and <= 1000;
}
