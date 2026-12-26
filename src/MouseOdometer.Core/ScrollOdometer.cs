namespace MouseOdometer.Core;

/// <summary>
/// Turns mouse wheel (and touchpad) scrolling into pages and adds them to today's total.
/// Scrolling up and down both count, just as moving the cursor back and forth does.
/// </summary>
public sealed class ScrollOdometer
{
    /// <summary>A page is a printed US Letter page: 9 inches of text at 6 lines to the inch.</summary>
    public const int LinesPerPage = 54;

    /// <summary>The wheel distance Windows reports for one notch. Smooth wheels report fractions of it.</summary>
    public const int UnitsPerNotch = 120;

    /// <summary>What Windows reports when the wheel is set to scroll one screen at a time.</summary>
    public const int WholeScreenPerNotch = -1;

    private readonly TimeProvider _time;
    private readonly DailyTally _pages;

    public ScrollOdometer(TimeProvider time, DailyTally pages)
    {
        _time = time ?? throw new ArgumentNullException(nameof(time));
        _pages = pages ?? throw new ArgumentNullException(nameof(pages));
    }

    public DailyTally Pages => _pages;

    public bool Paused { get; set; }

    /// <summary>Call for every vertical wheel event.</summary>
    /// <param name="wheelDelta">The signed wheel movement Windows reports.</param>
    /// <param name="linesPerNotch">The user's Windows setting for lines per notch, or <see cref="WholeScreenPerNotch"/>.</param>
    public void RecordWheel(int wheelDelta, int linesPerNotch)
    {
        if (Paused)
        {
            return;
        }

        var notches = Math.Abs((double)wheelDelta) / UnitsPerNotch;
        var pagesPerNotch = linesPerNotch == WholeScreenPerNotch ? 1.0 : (double)linesPerNotch / LinesPerPage;
        _pages.Add(DateOnly.FromDateTime(_time.GetLocalNow().DateTime), notches * pagesPerNotch);
    }
}
