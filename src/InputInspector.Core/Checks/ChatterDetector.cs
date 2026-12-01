namespace InputInspector.Core.Checks;

/// <summary>
/// Finds "chatter": a mouse button or key that sends a second press by itself, a few milliseconds after it was let go.
/// A person cannot press the same button again that fast, so a press that comes sooner than <see cref="Gap"/>
/// after the last release counts as a bad press.
/// </summary>
public sealed class ChatterDetector
{
    /// <summary>Mouse buttons: 80 ms. Keys: 30 ms (fast typists can tap a key again in about 60 ms).</summary>
    public static readonly TimeSpan MouseGap = TimeSpan.FromMilliseconds(80);
    public static readonly TimeSpan KeyGap = TimeSpan.FromMilliseconds(30);

    private readonly Dictionary<string, Item> _items = new();

    public ChatterDetector(TimeSpan gap) => Gap = gap;

    public TimeSpan Gap { get; }

    private sealed class Item
    {
        public int Presses;
        public int BadPresses;
        public TimeSpan? LastRelease;
        public bool Down;
    }

    /// <summary>A button or key went down. Returns true when this press is chatter.</summary>
    public bool Press(string name, TimeSpan time)
    {
        var item = Get(name);
        if (item.Down) return false; // auto-repeat while held is not a new press
        item.Down = true;
        item.Presses++;
        if (item.LastRelease is { } up && time - up < Gap)
        {
            item.BadPresses++;
            return true;
        }
        return false;
    }

    public void Release(string name, TimeSpan time)
    {
        var item = Get(name);
        item.Down = false;
        item.LastRelease = time;
    }

    public int Presses(string name) => _items.TryGetValue(name, out var i) ? i.Presses : 0;

    public int BadPresses(string name) => _items.TryGetValue(name, out var i) ? i.BadPresses : 0;

    /// <summary>Names with at least one bad press, worst first.</summary>
    public IReadOnlyList<string> Suspects =>
        _items.Where(p => p.Value.BadPresses > 0).OrderByDescending(p => p.Value.BadPresses).Select(p => p.Key).ToList();

    /// <summary>No presses: not tested. 1-2 bad presses: suspect. 3 or more: guilty.</summary>
    public Verdict VerdictFor(string name) => Judge(Presses(name), BadPresses(name));

    public Verdict Overall =>
        _items.Count == 0 ? Verdict.NotTested
            : _items.Values.Select(i => Judge(i.Presses, i.BadPresses)).Aggregate(Verdict.Clean, VerdictText.Worst);

    public static Verdict Judge(int presses, int bad) =>
        presses == 0 ? Verdict.NotTested : bad == 0 ? Verdict.Clean : bad < 3 ? Verdict.Suspect : Verdict.Guilty;

    public void Reset() => _items.Clear();

    private Item Get(string name)
    {
        if (!_items.TryGetValue(name, out var item)) _items[name] = item = new Item();
        return item;
    }
}
