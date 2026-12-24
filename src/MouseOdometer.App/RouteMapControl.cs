using System.Drawing.Drawing2D;
using MouseOdometer.Core;

namespace MouseOdometer.App;

/// <summary>
/// A simple drawn map of the route: the stops joined up, the part you've covered in colour,
/// and a marker for where you are. No map tiles, so it works offline.
/// </summary>
internal sealed class RouteMapControl : Control
{
    private TripProgress? _progress;

    public RouteMapControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Color.FromArgb(255, 236, 243, 248);
    }

    public void SetProgress(TripProgress progress)
    {
        _progress = progress;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_progress is not { } progress)
        {
            return;
        }

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var stops = progress.Route.Waypoints;

        // Flat projection: shrink longitude by cos(latitude) so shapes aren't stretched.
        var meanLat = stops.Average(w => w.Location.Latitude) * Math.PI / 180;
        var squash = Math.Cos(meanLat);
        double X(GeoPoint p) => p.Longitude * squash;
        double Y(GeoPoint p) => -p.Latitude;

        var minX = stops.Min(w => X(w.Location));
        var maxX = stops.Max(w => X(w.Location));
        var minY = stops.Min(w => Y(w.Location));
        var maxY = stops.Max(w => Y(w.Location));
        var margin = Font.Height * 2;
        var area = new RectangleF(margin, margin, Width - 2 * margin, Height - 2 * margin);
        if (area.Width <= 0 || area.Height <= 0)
        {
            return;
        }

        var spanX = Math.Max(maxX - minX, 1e-9);
        var spanY = Math.Max(maxY - minY, 1e-9);
        var scale = Math.Min(area.Width / spanX, area.Height / spanY);
        var offsetX = area.Left + (area.Width - spanX * scale) / 2;
        var offsetY = area.Top + (area.Height - spanY * scale) / 2;
        PointF ToScreen(GeoPoint p) => new((float)(offsetX + (X(p) - minX) * scale), (float)(offsetY + (Y(p) - minY) * scale));

        var all = stops.Select(w => ToScreen(w.Location)).ToArray();
        var done = all.Take(progress.ReachedCount).Append(ToScreen(progress.Position)).ToArray();
        var lineWidth = Math.Max(3f, Font.Height / 4f);

        using (var road = new Pen(Color.FromArgb(255, 170, 182, 196), lineWidth) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawLines(road, all);
        }

        if (done.Length >= 2)
        {
            using var traveled = new Pen(Color.FromArgb(255, 90, 160, 220), lineWidth) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLines(traveled, done);
        }

        var dot = lineWidth * 1.8f;
        using var reachedBrush = new SolidBrush(Color.FromArgb(255, 90, 160, 220));
        using var aheadBrush = new SolidBrush(Color.White);
        using var outline = new Pen(Color.FromArgb(255, 110, 122, 136), 1.5f);
        using var textBrush = new SolidBrush(Color.FromArgb(255, 40, 48, 60));
        for (var i = 0; i < all.Length; i++)
        {
            var p = all[i];
            g.FillEllipse(i < progress.ReachedCount ? reachedBrush : aheadBrush, p.X - dot / 2, p.Y - dot / 2, dot, dot);
            g.DrawEllipse(outline, p.X - dot / 2, p.Y - dot / 2, dot, dot);
        }

        // Label only the start, the finish and the next stop, so names don't pile up.
        var labelled = new HashSet<int> { 0, all.Length - 1 };
        if (!progress.Finished)
        {
            labelled.Add(progress.ReachedCount);
        }

        foreach (var i in labelled)
        {
            DrawLabel(g, stops[i].Name, all[i], textBrush);
        }

        var you = ToScreen(progress.Position);
        var marker = dot * 1.8f;
        using var youBrush = new SolidBrush(Color.FromArgb(255, 255, 112, 67));
        using var youEdge = new Pen(Color.White, 2f);
        g.FillEllipse(youBrush, you.X - marker / 2, you.Y - marker / 2, marker, marker);
        g.DrawEllipse(youEdge, you.X - marker / 2, you.Y - marker / 2, marker, marker);
    }

    private void DrawLabel(Graphics g, string text, PointF at, Brush brush)
    {
        var size = g.MeasureString(text, Font);
        var x = Math.Clamp(at.X + 8, 2, Math.Max(2, Width - size.Width - 2));
        var y = Math.Clamp(at.Y - size.Height - 4, 2, Math.Max(2, Height - size.Height - 2));
        using var back = new SolidBrush(Color.FromArgb(200, 255, 255, 255));
        g.FillRectangle(back, x - 2, y, size.Width + 4, size.Height);
        g.DrawString(text, Font, brush, x, y);
    }
}
