namespace InputInspector.Core.Checks;

/// <summary>
/// Stick drift: a thumbstick that reports movement while nobody touches it.
/// The user lets go of the controller; the program reads the sticks for a few seconds.
/// Values are from -1 to 1 on each axis.
/// </summary>
public sealed class StickDrift
{
    /// <summary>Under 5 %: clean. Under 12 %: suspect (most games ignore this much). More: guilty (games see it).</summary>
    public const double CleanLimit = 0.05;
    public const double SuspectLimit = 0.12;

    private readonly List<double> _left = new();
    private readonly List<double> _right = new();

    public void Add(double lx, double ly, double rx, double ry)
    {
        _left.Add(Math.Sqrt(lx * lx + ly * ly));
        _right.Add(Math.Sqrt(rx * rx + ry * ry));
    }

    public int Samples => _left.Count;

    /// <summary>How far the stick is off center at rest (the middle value, so one bump does not count).</summary>
    public double LeftOffset => Median(_left);

    public double RightOffset => Median(_right);

    public Verdict Left => Judge(_left);

    public Verdict Right => Judge(_right);

    public static Verdict Judge(double offset) =>
        offset < CleanLimit ? Verdict.Clean : offset < SuspectLimit ? Verdict.Suspect : Verdict.Guilty;

    private static Verdict Judge(List<double> values) => values.Count == 0 ? Verdict.NotTested : Judge(Median(values));

    public void Reset()
    {
        _left.Clear();
        _right.Clear();
    }

    private static double Median(List<double> values)
    {
        if (values.Count == 0) return 0;
        var sorted = values.OrderBy(v => v).ToList();
        return sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) / 2;
    }
}
