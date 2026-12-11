namespace InputInspector.Core.Checks;

/// <summary>
/// Mouse Aim Check: three small sensor tests that use raw mouse counts (what the sensor really reports, before
/// Windows speed or "Enhance pointer precision").
/// </summary>
public static class AimCheck
{
    /// <summary>DPI values that mice ship with. The measured value is shown next to the nearest one.</summary>
    public static readonly int[] CommonDpi = { 400, 800, 1000, 1200, 1600, 2000, 2400, 3200, 4000, 6400, 8000, 12000, 16000, 26000 };

    /// <summary>The distances the user can move the mouse for the DPI test, in centimeters.</summary>
    public static readonly (string Name, double Cm)[] Distances =
    {
        ("10 cm on a ruler", 10.0),
        ("4 inches on a ruler", 10.16),
        ("The long side of a bank card (8.56 cm)", 8.56),
    };

    /// <summary>A DPI test needs at least this many counts, else the move was too short to measure.</summary>
    public const int MinDpiCounts = 100;

    /// <summary>Counts per inch from the counts the mouse sent over a known distance. Null when the move was too short.</summary>
    public static (double Dpi, int Nearest)? Dpi(int counts, double cm)
    {
        counts = Math.Abs(counts);
        if (counts < MinDpiCounts || cm <= 0) return null;
        var dpi = counts / (cm / 2.54);
        var nearest = CommonDpi.OrderBy(d => Math.Abs(d - dpi)).First();
        return (dpi, nearest);
    }

    /// <summary>A move whose path is this much longer than the straight line from start to end was not straight.</summary>
    public const double StraightLimit = 1.12;

    /// <summary>Runs that differ by more than this (percent of the average) are not steady enough to trust.</summary>
    public const double SteadySpread = 5.0;

    /// <summary>The average of the measured runs, the nearest common DPI, and how far apart the runs are (percent).</summary>
    public static (double Average, int Nearest, double SpreadPercent)? Average(IReadOnlyList<double> runs)
    {
        if (runs.Count == 0) return null;
        var average = runs.Average();
        var spread = average <= 0 ? 0 : (runs.Max() - runs.Min()) / average * 100;
        return (average, CommonDpi.OrderBy(d => Math.Abs(d - average)).First(), spread);
    }

    /// <summary>
    /// Shaky tracking: movement reports while nobody touches the mouse. A good sensor on a mouse pad sends nothing.
    /// One short twitch can be a desk bump (suspect); more is sensor noise or a dirty sensor (guilty).
    /// </summary>
    public static Verdict StillTest(int reports, int counts)
    {
        if (reports == 0) return Verdict.Clean;
        return reports <= 3 && counts <= 5 ? Verdict.Suspect : Verdict.Guilty;
    }

    /// <summary>A snapping test needs this much sideways movement (counts) to say anything.</summary>
    public const int MinSnapCounts = 400;

    /// <summary>Below this share of up-down movement, a hand-drawn line is "too straight".</summary>
    public const double SnapRatio = 0.01;

    /// <summary>
    /// Angle snapping: some mice straighten lines that are almost level. A person cannot draw a perfectly level line,
    /// so a slow, hand-drawn sideways line always has a little up-down movement. When the mouse sends almost none
    /// (under 1 % of the sideways movement), snapping is on. Null when the line was too short.
    /// </summary>
    public static (Verdict Verdict, double Ratio)? Snapping(IEnumerable<(int Dx, int Dy)> moves)
    {
        long sideways = 0, upDown = 0;
        foreach (var (dx, dy) in moves)
        {
            sideways += Math.Abs(dx);
            upDown += Math.Abs(dy);
        }
        if (sideways < MinSnapCounts) return null;
        var ratio = (double)upDown / sideways;
        if (ratio > 1) return null; // the line went up or down, not sideways
        return (ratio < SnapRatio ? Verdict.Suspect : Verdict.Clean, ratio);
    }
}

/// <summary>Why a DPI run gave no number.</summary>
public enum DpiProblem { None, TooShort, NotStraight }

/// <summary>One DPI run: the counts per inch, the nearest common value, or the problem that stopped it.</summary>
public readonly record struct DpiRun(double Dpi, int Nearest, long Counts, DpiProblem Problem);

/// <summary>
/// Adds up the raw counts of one DPI run. Each mouse (raw input device) is kept apart, so a touchpad or a second
/// mouse on the desk does not add to the result: the run uses the device that moved the most.
/// </summary>
public sealed class DpiTracker
{
    /// <summary>The path length is measured in steps of this many counts, so one-count jitter does not make it longer.</summary>
    private const int SampleCounts = 40;

    private sealed class Track
    {
        public long X, Y, SampleX, SampleY;
        public double Path;
    }

    private readonly Dictionary<nint, Track> _tracks = new();

    public void Add(nint device, int dx, int dy)
    {
        if (dx == 0 && dy == 0) return;
        if (!_tracks.TryGetValue(device, out var t)) _tracks[device] = t = new Track();
        t.X += dx;
        t.Y += dy;
        if (Math.Abs(t.X - t.SampleX) + Math.Abs(t.Y - t.SampleY) >= SampleCounts) Sample(t);
    }

    private static void Sample(Track t)
    {
        t.Path += Math.Sqrt(Sq(t.X - t.SampleX) + Sq(t.Y - t.SampleY));
        t.SampleX = t.X;
        t.SampleY = t.Y;
    }

    private static double Sq(long v) => (double)v * v;

    private Track? Main => _tracks.Values.OrderByDescending(t => Sq(t.X) + Sq(t.Y)).FirstOrDefault();

    /// <summary>The straight-line counts so far (live display while the user moves).</summary>
    public long Counts => Main is { } t ? (long)Math.Round(Math.Sqrt(Sq(t.X) + Sq(t.Y))) : 0;

    public void Clear() => _tracks.Clear();

    /// <summary>The result for a move over a known distance in centimeters.</summary>
    public DpiRun Finish(double cm)
    {
        if (Main is not { } t) return new DpiRun(0, 0, 0, DpiProblem.TooShort);
        Sample(t);
        var counts = Counts;
        if (AimCheck.Dpi((int)Math.Min(counts, int.MaxValue), cm) is not { } r) return new DpiRun(0, 0, counts, DpiProblem.TooShort);
        if (t.Path > counts * AimCheck.StraightLimit) return new DpiRun(r.Dpi, r.Nearest, counts, DpiProblem.NotStraight);
        return new DpiRun(r.Dpi, r.Nearest, counts, DpiProblem.None);
    }
}

/// <summary>Webcam Picture Test: is the real frame rate close to what the camera promises, and is the picture not black.</summary>
public static class PictureCheck
{
    /// <summary>Frames per second measured over a time span.</summary>
    public static double Fps(int frames, TimeSpan span) => span <= TimeSpan.Zero ? 0 : frames / span.TotalSeconds;

    /// <summary>Average brightness (0-255) under this counts as a black picture (lens cover, privacy shutter).</summary>
    public const double BlackLevel = 8;

    public static Verdict Judge(double measuredFps, double promisedFps, double brightness)
    {
        if (measuredFps <= 0.5) return Verdict.Guilty;            // no picture
        if (brightness < BlackLevel) return Verdict.Suspect;       // a picture, but black
        if (promisedFps > 0 && measuredFps < promisedFps * 0.85) return Verdict.Suspect;
        return Verdict.Clean;
    }

    /// <summary>The average brightness of a BGRA picture, from every 16th pixel (fast enough for every frame).</summary>
    public static double Brightness(ReadOnlySpan<byte> bgra)
    {
        long sum = 0;
        var n = 0;
        for (var i = 0; i + 3 < bgra.Length; i += 64)
        {
            sum += (bgra[i] * 29 + bgra[i + 1] * 150 + bgra[i + 2] * 77) >> 8; // B, G, R weights
            n++;
        }
        return n == 0 ? 0 : (double)sum / n;
    }
}
