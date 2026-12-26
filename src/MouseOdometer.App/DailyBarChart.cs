using System.Globalization;
using MouseOdometer.Core;

namespace MouseOdometer.App;

/// <summary>A small bar chart of the last couple of weeks, today's bar highlighted.</summary>
internal sealed class DailyBarChart : Control
{
    private IReadOnlyList<DayAmount> _days = Array.Empty<DayAmount>();
    private Func<double, string> _format = amount => amount.ToString(CultureInfo.CurrentCulture);
    private DateOnly _today;

    public DailyBarChart()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = SystemColors.Window;
    }

    public void SetData(IReadOnlyList<DayAmount> days, Func<double, string> format, DateOnly today)
    {
        _days = days;
        _format = format;
        _today = today;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        if (_days.Count == 0)
        {
            return;
        }

        var labelHeight = Font.Height + 4;
        var valueHeight = Font.Height + 2;
        var plot = new Rectangle(8, valueHeight + 4, Width - 16, Height - labelHeight - valueHeight - 8);
        if (plot.Width <= 0 || plot.Height <= 0)
        {
            return;
        }

        var max = Math.Max(_days.Max(d => d.Amount), 1e-9);
        var slot = plot.Width / (float)_days.Count;
        var barWidth = Math.Max(2f, slot * 0.7f);

        using var axisPen = new Pen(SystemColors.ControlDark);
        g.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);

        using var barBrush = new SolidBrush(Color.FromArgb(255, 90, 160, 220));
        using var todayBrush = new SolidBrush(Color.FromArgb(255, 255, 112, 67));
        using var textBrush = new SolidBrush(ForeColor);
        using var dimBrush = new SolidBrush(SystemColors.GrayText);
        var center = new StringFormat { Alignment = StringAlignment.Center };

        for (var i = 0; i < _days.Count; i++)
        {
            var day = _days[i];
            var x = plot.Left + i * slot + (slot - barWidth) / 2;
            var height = (float)(day.Amount / max * plot.Height);
            if (day.Amount > 0)
            {
                height = Math.Max(height, 2);
            }

            var isToday = day.Date == _today;
            g.FillRectangle(isToday ? todayBrush : barBrush, x, plot.Bottom - height, barWidth, height);

            var labelRect = new RectangleF(plot.Left + i * slot - slot, plot.Bottom + 2, slot * 3, labelHeight);
            if (isToday || (_days.Count - 1 - i) % 2 == 0)
            {
                var label = isToday ? "Today" : day.Date.ToString("MM-dd", CultureInfo.InvariantCulture);
                g.DrawString(label, Font, isToday ? textBrush : dimBrush, labelRect, center);
            }

            if (isToday || day.Amount >= max)
            {
                var valueRect = new RectangleF(x - slot, plot.Bottom - height - valueHeight - 2, barWidth + 2 * slot, valueHeight);
                g.DrawString(_format(day.Amount), Font, textBrush, valueRect, center);
            }
        }
    }
}
