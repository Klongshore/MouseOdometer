using System.Drawing.Drawing2D;

namespace MouseOdometer.App;

/// <summary>Draws the little speedometer used for the tray and the windows, at whatever size Windows wants.</summary>
internal static class OdometerIcon
{
    public static Icon Create(int size)
    {
        using var bitmap = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            var pad = Math.Max(1f, size / 16f);
            var dial = new RectangleF(pad, pad, size - 2 * pad, size - 2 * pad);
            using (var face = new SolidBrush(Color.FromArgb(255, 32, 42, 58)))
            {
                g.FillEllipse(face, dial);
            }

            var arcInset = size / 5.5f;
            var arc = RectangleF.Inflate(dial, -arcInset / 2, -arcInset / 2);
            using (var track = new Pen(Color.FromArgb(255, 120, 200, 255), Math.Max(1.5f, size / 9f)))
            {
                track.StartCap = track.EndCap = LineCap.Round;
                g.DrawArc(track, arc, 150, 240);
            }

            var center = new PointF(size / 2f, size / 2f);
            var angle = -40 * Math.PI / 180; // needle pointing up and to the right
            var length = arc.Width / 2f;
            var tip = new PointF(center.X + (float)(Math.Cos(angle) * length), center.Y + (float)(Math.Sin(angle) * length));
            using (var needle = new Pen(Color.FromArgb(255, 255, 112, 67), Math.Max(1.5f, size / 10f)))
            {
                needle.StartCap = needle.EndCap = LineCap.Round;
                g.DrawLine(needle, center, tip);
            }

            var hub = Math.Max(2f, size / 7f);
            using var hubBrush = new SolidBrush(Color.White);
            g.FillEllipse(hubBrush, center.X - hub / 2, center.Y - hub / 2, hub, hub);
        }

        var handle = bitmap.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(handle);
            return (Icon)temp.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(handle);
        }
    }
}
