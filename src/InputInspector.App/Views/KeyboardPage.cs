using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using InputInspector.App.Services;
using InputInspector.Core.Checks;

namespace InputInspector.App.Views;

/// <summary>
/// Key test: an on-screen keyboard that lights each key while it is held and marks it when it worked.
/// Keys are read from the window's own key messages (no system-wide hook), only while this page is open.
/// </summary>
public sealed class KeyboardPage(IPageHost host) : CheckPage(host)
{
    public override string Name => "Keyboard";
    public override string Glyph => Ui.KeyboardGlyph;
    protected override string Line => "Press every key once. Keys you tested turn grey.";
    protected override string Details =>
        "Held keys light up. A key that sends two presses when you press it once (a worn switch) is counted as a double press.\n\n" +
        "\"Most keys at once\" shows how many keys the keyboard reports together. Gaming keyboards report 6 or more.\n\n" +
        "Windows keeps a few keys for itself: the Windows key opens Start and Print Screen may take a screenshot. That is normal. " +
        "Keys work by their place on the board, so the test works with every keyboard language.";

    private const double Unit = 44;
    private readonly ChatterDetector _keys = new(ChatterDetector.KeyGap);
    private readonly Dictionary<string, Border> _caps = new();
    private readonly HashSet<string> _held = new();
    private readonly HashSet<string> _tested = new();
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private readonly TextBlock _count = Ui.Text("0 of 104", 15);
    private readonly TextBlock _rollover = Ui.Text("0", 15);
    private readonly ContentControl _chatterTag = new() { Content = Ui.Tag(Verdict.NotTested) };
    private readonly TextBlock _chatterNote = Ui.Muted("");
    private int _maxHeld;
    private HwndSource? _source;

    protected override FrameworkElement Build()
    {
        var board = new Canvas { Width = KeyboardLayout.Width * Unit, Height = KeyboardLayout.Height * Unit };
        foreach (var key in KeyboardLayout.Keys)
        {
            var label = new TextBlock
            {
                Text = key.Label, FontSize = key.Label.Length > 3 ? 11 : 14, TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            };
            label.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            var cap = new Border
            {
                Width = key.W * Unit - 4, Height = key.H * Unit - 4, CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(1),
                Child = label, ToolTip = key.Label.Length == 0 ? "Space" : key.Label,
            };
            Paint(cap, "InputBrush", "LineBrush", "TextBrush");
            Canvas.SetLeft(cap, key.X * Unit + 2);
            Canvas.SetTop(cap, key.Y * Unit + 2);
            board.Children.Add(cap);
            _caps[key.Id] = cap;
        }
        // The keyboard scales to the card (crisp vector shapes), so it fits a narrow or tall window too.
        var view = new Viewbox { Child = board, Stretch = Stretch.Uniform, MaxHeight = KeyboardLayout.Height * Unit * 1.25,
            HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 18) };

        var facts = Ui.Stack(
            Ui.Fact("Keys tested", _count),
            Ui.Fact("Most keys at once", _rollover, "Hold down several keys together, for example W, A, S, D, Shift and Space. " +
                                                     "If a key does not light up while others are held, the keyboard cannot report that many at once."),
            Ui.Fact("Double presses", Ui.Stack(_chatterTag, _chatterNote.WithMargin(0, 4, 0, 0)),
                "A double press is a second press less than 30 ms after the key was let go. People cannot type that fast, so it comes from the switch."));

        return Ui.Card(Ui.Stack(Ui.CardTitle("Key Test"), view, facts, Ui.Buttons(Ui.Button("Start Over", Reset))));
    }

    private static void Paint(Border cap, string background, string border, string text)
    {
        cap.SetResourceReference(Border.BackgroundProperty, background);
        cap.SetResourceReference(Border.BorderBrushProperty, border);
        ((TextBlock)cap.Child).SetResourceReference(TextBlock.ForegroundProperty, text);
    }

    public override void OnShown()
    {
        _source = Host.Source;
        _source?.AddHook(Hook);
    }

    public override void OnHidden()
    {
        _source?.RemoveHook(Hook);
        _source = null;
        foreach (var id in _held.ToList()) Up(id);
    }

    private const int WmKeyDown = 0x0100, WmKeyUp = 0x0101, WmSysKeyDown = 0x0104, WmSysKeyUp = 0x0105;
    private const int VkF4 = 0x73, VkTab = 0x09;

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg is not (WmKeyDown or WmKeyUp or WmSysKeyDown or WmSysKeyUp)) return IntPtr.Zero;
        var vk = (int)wParam;
        var bits = (long)lParam;
        var scan = (int)((bits >> 16) & 0xFF);
        var extended = ((bits >> 24) & 1) != 0;
        var id = KeyboardLayout.IdFor(vk, scan, extended);
        if (msg is WmKeyDown or WmSysKeyDown) Down(id); else Up(id);
        // Keep Alt+F4 and Alt+Tab working; every other key is only for the test (no menu, no focus jumps).
        var alt = ((bits >> 29) & 1) != 0;
        handled = !(alt && vk is VkF4 or VkTab);
        return IntPtr.Zero;
    }

    private void Down(string id)
    {
        if (!_caps.TryGetValue(id, out var cap) || _held.Contains(id)) return;
        _held.Add(id);
        if (_keys.Press(id, _clock.Elapsed)) Log.Info("keyboard", $"Double press on key {id}");
        _tested.Add(id);
        _maxHeld = Math.Max(_maxHeld, _held.Count);
        Paint(cap, "LitBrush", "LitBrush", "OnLitBrush");
        Show();
    }

    private void Up(string id)
    {
        if (!_caps.TryGetValue(id, out var cap)) return;
        // Print Screen sends only "up" (Windows takes the "down"), so an up without a down still counts as tested.
        if (!_held.Remove(id))
        {
            _keys.Press(id, _clock.Elapsed);
            _tested.Add(id);
        }
        _keys.Release(id, _clock.Elapsed);
        var bad = _keys.BadPresses(id) > 0;
        Paint(cap, "DoneBrush", bad ? "BadBrush" : "DoneBrush", "TextBrush");
        Show();
    }

    private void Show()
    {
        _count.Text = $"{_tested.Count} of {KeyboardLayout.Keys.Count}";
        _rollover.Text = _maxHeld.ToString();
        var verdict = _keys.Overall;
        _chatterTag.Content = Ui.Tag(verdict);
        var suspects = _keys.Suspects.Select(id => KeyboardLayout.Find(id)?.Label is { Length: > 0 } l ? l : "Space").ToList();
        _chatterNote.Text = suspects.Count == 0 ? "" : "On: " + string.Join(", ", suspects);
        Results.Keyboard = verdict;
        if (_tested.Count == KeyboardLayout.Keys.Count && _held.Count == 0) Host.Say("Every key has alibi. Case closed, da.");
    }

    private void Reset()
    {
        _keys.Reset();
        _tested.Clear();
        _maxHeld = _held.Count;
        foreach (var cap in _caps.Values) Paint(cap, "InputBrush", "LineBrush", "TextBrush");
        Show();
    }
}
