using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using MouseOdometer.Core;

namespace MouseOdometer.App;

/// <summary>
/// Draws the connected monitors, laid out as they are in Windows, shaded by how long the cursor has
/// spent in each part. Point at a spot to see its time.
/// </summary>
internal sealed class HeatmapControl : Control
{
    /// <summary>One hue from nothing to the busiest spot, so darker always means longer.</summary>
    private static readonly Color[] Ramp =
    {
        Color.White,
        Color.FromArgb(0xCC, 0xE3, 0xFD),
        Color.FromArgb(0x9D, 0xC8, 0xF7),
        Color.FromArgb(0x6A, 0xAB, 0xF1),
        Color.FromArgb(0x33, 0x8C, 0xED),
        Color.FromArgb(0x23, 0x70, 0xCD),
        Color.FromArgb(0x17, 0x57, 0xAC),
        Color.FromArgb(0x0E, 0x3D, 0x7E),
    };

    private readonly ToolTip _tip = new();
    private IReadOnlyList<ScreenHeat> _screens = Array.Empty<ScreenHeat>();
    private string _tipText = string.Empty;

    public HeatmapControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Color.FromArgb(255, 236, 243, 248);
        AccessibleName = "Cursor heatmap";
    }

    public void SetScreens(IReadOnlyList<ScreenHeat> screens)
    {
        _screens = screens;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var busiest = _screens.Count == 0 ? 0 : _screens.Max(s => s.BusiestSeconds);
        using var outline = new Pen(Color.FromArgb(255, 110, 122, 136), 1.5f);
        foreach (var (screen, area) in PlaceScreens())
        {
            DrawScreen(g, screen, area, busiest);
            g.DrawRectangle(outline, area.X, area.Y, area.Width, area.Height);
        }

        DrawLegend(g);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var text = DescribeSpot(e.Location);
        if (text != _tipText)
        {
            _tipText = text;
            _tip.SetToolTip(this, text);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tip.Dispose();
        }

        base.Dispose(disposing);
    }

    private int LegendHeight => Font.Height * 2;

    private string DescribeSpot(Point at)
    {
        foreach (var (screen, area) in PlaceScreens())
        {
            if (!area.Contains(at))
            {
                continue;
            }

            var column = Math.Clamp((int)((at.X - area.X) / area.Width * screen.Columns), 0, screen.Columns - 1);
            var row = Math.Clamp((int)((at.Y - area.Y) / area.Height * screen.Rows), 0, screen.Rows - 1);
            var seconds = screen.SecondsAt(column, row);
            var total = _screens.Sum(s => s.TotalSeconds);
            return seconds > 0
                ? string.Format(CultureInfo.CurrentCulture, "{0} here ({1:P1} of the time)", DurationFormatter.Format(seconds), seconds / total)
                : "Your cursor hasn't been here yet";
        }

        return string.Empty;
    }

    /// <summary>Where each monitor goes in this control: the whole desktop shrunk to fit, above the legend.</summary>
    private IEnumerable<(ScreenHeat Screen, RectangleF Area)> PlaceScreens()
    {
        var margin = Font.Height;
        var space = new RectangleF(margin, margin, Width - 2 * margin, Height - 2 * margin - LegendHeight);
        if (_screens.Count == 0 || space.Width <= 0 || space.Height <= 0)
        {
            yield break;
        }

        var left = _screens.Min(s => s.Bounds.Left);
        var top = _screens.Min(s => s.Bounds.Top);
        double width = _screens.Max(s => s.Bounds.Right) - left;
        double height = _screens.Max(s => s.Bounds.Bottom) - top;
        var scale = Math.Min(space.Width / width, space.Height / height);
        var offsetX = space.Left + (space.Width - width * scale) / 2;
        var offsetY = space.Top + (space.Height - height * scale) / 2;
        foreach (var screen in _screens)
        {
            yield return (screen, new RectangleF(
                (float)(offsetX + (screen.Bounds.Left - left) * scale),
                (float)(offsetY + (screen.Bounds.Top - top) * scale),
                (float)(screen.Bounds.Width * scale),
                (float)(screen.Bounds.Height * scale)));
        }
    }

    private static void DrawScreen(Graphics g, ScreenHeat screen, RectangleF area, double busiest)
    {
        // One pixel per cell, then stretched smoothly over the monitor's outline.
        using var cells = new Bitmap(screen.Columns, screen.Rows, PixelFormat.Format32bppArgb);
        for (var row = 0; row < screen.Rows; row++)
        {
            for (var column = 0; column < screen.Columns; column++)
            {
                cells.SetPixel(column, row, ColorFor(HeatScale.Level(screen.SecondsAt(column, row), busiest)));
            }
        }

        using var edges = new ImageAttributes();
        edges.SetWrapMode(WrapMode.TileFlipXY); // stops the outermost cells fading into the background
        var state = g.Save();
        g.InterpolationMode = InterpolationMode.Bilinear;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        var corners = new[] { new PointF(area.Left, area.Top), new PointF(area.Right, area.Top), new PointF(area.Left, area.Bottom) };
        g.DrawImage(cells, corners, new RectangleF(0, 0, screen.Columns, screen.Rows), GraphicsUnit.Pixel, edges);
        g.Restore(state);
    }

    private void DrawLegend(Graphics g)
    {
        const string Less = "Less time";
        const string More = "More time";
        const int Steps = 48;
        using var text = new SolidBrush(Color.FromArgb(255, 40, 48, 60));
        using var outline = new Pen(Color.FromArgb(255, 110, 122, 136));
        var lessWidth = g.MeasureString(Less, Font).Width;
        var barWidth = Font.Height * 8f;
        var barHeight = Font.Height * 0.7f;
        var gap = Font.Height * 0.4f;
        var x = Font.Height;
        var textTop = Height - LegendHeight + (LegendHeight - Font.Height) / 2f - Font.Height * 0.3f;
        var barTop = textTop + (Font.Height - barHeight) / 2;

        g.DrawString(Less, Font, text, x, textTop);
        var barLeft = x + lessWidth + gap;
        for (var i = 0; i < Steps; i++)
        {
            using var step = new SolidBrush(ColorFor(i / (Steps - 1.0)));
            g.FillRectangle(step, barLeft + i * barWidth / Steps, barTop, barWidth / Steps + 0.5f, barHeight);
        }

        g.DrawRectangle(outline, barLeft, barTop, barWidth, barHeight);
        g.DrawString(More, Font, text, barLeft + barWidth + gap, textTop);
    }

    private static Color ColorFor(double level)
    {
        var position = Math.Clamp(level, 0, 1) * (Ramp.Length - 1);
        var index = Math.Min((int)position, Ramp.Length - 2);
        var (from, to, t) = (Ramp[index], Ramp[index + 1], position - index);
        int Mix(int a, int b) => (int)Math.Round(a + (b - a) * t);
        return Color.FromArgb(Mix(from.R, to.R), Mix(from.G, to.G), Mix(from.B, to.B));
    }
}
