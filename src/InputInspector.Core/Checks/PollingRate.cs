namespace InputInspector.Core.Checks;

/// <summary>
/// Measures how many times per second the mouse reports its movement (the polling rate).
/// The program counts raw mouse reports while the user moves the mouse. Only time slices with steady movement count:
/// a slice where the mouse stood still part of the time would show a rate that is too low.
/// </summary>
public sealed class PollingRate
{
    /// <summary>The rates that mice use.</summary>
    public static readonly int[] Standard = { 125, 250, 500, 1000, 2000, 4000, 8000 };

    private static readonly TimeSpan Slice = TimeSpan.FromMilliseconds(250);
    private const int SlicesNeeded = 8; // 2 seconds of steady movement

    private readonly List<double> _rates = new();
    private TimeSpan _sliceStart = TimeSpan.MinValue;
    private TimeSpan _lastReport;
    private int _count;
    private TimeSpan _longestGap;

    /// <summary>One raw mouse movement report arrived.</summary>
    public void Report(TimeSpan time)
    {
        if (_sliceStart == TimeSpan.MinValue || time - _lastReport > TimeSpan.FromMilliseconds(40))
        {
            // First report, or the mouse stood still: start a new slice.
            _sliceStart = time;
            _count = 0;
            _longestGap = TimeSpan.Zero;
        }
        else
        {
            var gap = time - _lastReport;
            if (gap > _longestGap) _longestGap = gap;
        }
        _count++;
        _lastReport = time;

        if (time - _sliceStart >= Slice)
        {
            var seconds = (time - _sliceStart).TotalSeconds;
            // A slice counts only when the reports came steadily (no pause longer than 3 normal report gaps at 125 Hz).
            if (_longestGap < TimeSpan.FromMilliseconds(24) && _count > 1) _rates.Add((_count - 1) / seconds);
            _sliceStart = time;
            _count = 1;
            _longestGap = TimeSpan.Zero;
        }
    }

    /// <summary>0..1: how much steady movement is measured, of what the result needs.</summary>
    public double Progress => Math.Min(1.0, _rates.Count / (double)SlicesNeeded);

    public bool HasResult => _rates.Count >= SlicesNeeded;

    /// <summary>The highest measured rate (a mouse reports at most at its rate, and slower only when it moves slowly).</summary>
    public double Measured => _rates.Count == 0 ? 0 : Percentile(_rates, 0.9);

    /// <summary>The standard rate that is nearest to the measured rate, or 0 when there is no result yet.</summary>
    public int Nearest => HasResult ? NearestStandard(Measured) : 0;

    public static int NearestStandard(double hz) =>
        Standard.OrderBy(s => Math.Abs(Math.Log(hz / s))).First();

    /// <summary>
    /// Clean when the measured rate is within 15 % of a standard rate. Suspect when it is between two rates
    /// (unsteady reports, a weak wireless link or a busy USB port).
    /// </summary>
    public Verdict Verdict
    {
        get
        {
            if (!HasResult) return Verdict.NotTested;
            var nearest = Nearest;
            return Math.Abs(Measured - nearest) / nearest <= 0.15 ? Verdict.Clean : Verdict.Suspect;
        }
    }

    public void Reset()
    {
        _rates.Clear();
        _sliceStart = TimeSpan.MinValue;
        _count = 0;
    }

    private static double Percentile(List<double> values, double p)
    {
        var sorted = values.OrderBy(v => v).ToList();
        var index = (int)Math.Round(p * (sorted.Count - 1));
        return sorted[index];
    }
}
