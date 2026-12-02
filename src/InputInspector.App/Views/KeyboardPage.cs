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
    protected override string Line => "Pick your keyboard size, then press every key once.";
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
    private readonly TextBlock _count = Ui.Text("", 15);
    private readonly TextBlock _rollover = Ui.Text("0", 15);
    private readonly ContentControl _chatterTag = new() { Content = Ui.Tag(Verdict.NotTested) };
    private readonly TextBlock _chatterNote = Ui.Muted("");
    private int _maxHeld;

    private readonly ContentControl _boardHost = new();
    private readonly Dictionary<KeyboardSize, RadioButton> _sizeButtons = new();

    /// <summary>Picks a size as if the user clicked it (used by the layout screenshots).</summary>
    public void PickSize(KeyboardSize size) => _sizeButtons[size].IsChecked = true;
    private readonly TextBlock _sizeNote = Ui.Muted("", 13);
    private KeyboardMap _map = KeyboardLayout.Map(AppData.Settings.KeyboardSize);

    protected override FrameworkElement Build()
    {
        // Size picker: the five most common keyboard sizes. The choice is remembered.
        var sizes = new WrapPanel { Margin = new Thickness(0, 0, 0, 4) };
        foreach (var map in KeyboardLayout.Maps)
        {
            var option = new RadioButton { Content = map.Name, GroupName = "kbsize", IsChecked = map.Size == _map.Size,
                Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(12, 6, 12, 6), ToolTip = map.Explain };
            option.SetResourceReference(FrameworkElement.StyleProperty, "TabButton");
            option.Checked += (_, _) => UseMap(map);
            sizes.Children.Add(option);
            _sizeButtons[map.Size] = option;
        }
        var sizeRow = Ui.WithInfo(Ui.Muted("Keyboard size", 13), "Pick the size that looks like your keyboard. Hover a size to see what it has.\n\n" +
            "The Fn key and light keys are not shown: the keyboard handles them itself and never tells Windows, so no program can test them.");
        sizeRow.Margin = new Thickness(0, 0, 0, 8);
        _sizeNote.Margin = new Thickness(0, 0, 0, 14);
        DrawBoard();

        var facts = Ui.Stack(
            Ui.Fact("Keys tested", _count),
            Ui.Fact("Most keys at once", _rollover, "Hold down several keys together, for example W, A, S, D, Shift and Space. " +
                                                     "If a key does not light up while others are held, the keyboard cannot report that many at once."),
            Ui.Fact("Double presses", Ui.Stack(_chatterTag, _chatterNote.WithMargin(0, 4, 0, 0)),
                "A double press is a second press less than 30 ms after the key was let go. People cannot type that fast, so it comes from the switch."));

        Show();
        return Ui.Card(Ui.Stack(Ui.CardTitle("Key Test"), sizeRow, sizes, _sizeNote, _boardHost, facts, Ui.Buttons(Ui.Button("Start Over", Reset))));
    }

    private void UseMap(KeyboardMap map)
    {
        if (map.Size == _map.Size) return;
        _map = map;
        AppData.Settings.KeyboardSize = map.Size;
        AppData.Save();
        Log.Info("keyboard", $"Size {map.Name}");
        DrawBoard();
        Reset();
    }

    private void DrawBoard()
    {
        _caps.Clear();
        _sizeNote.Text = _map.Explain;
        var board = new Canvas { Width = _map.Width * Unit, Height = _map.Height * Unit };
        foreach (var key in _map.Keys)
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
            Paint(cap, _tested.Contains(key.Id) ? "DoneBrush" : "InputBrush", _tested.Contains(key.Id) ? "DoneBrush" : "LineBrush", "TextBrush");
            Canvas.SetLeft(cap, key.X * Unit + 2);
            Canvas.SetTop(cap, key.Y * Unit + 2);
            board.Children.Add(cap);
            _caps[key.Id] = cap;
        }
        // The keyboard scales to the card (crisp vector shapes), so it fits a narrow or tall window too.
        // Smaller keyboards are not blown up bigger than a full one: same key size for every size.
        _boardHost.Content = new Viewbox { Child = board, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly,
            MaxWidth = _map.Width * Unit, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 18) };
    }

    private static void Paint(Border cap, string background, string border, string text)
    {
        cap.SetResourceReference(Border.BackgroundProperty, background);
        cap.SetResourceReference(Border.BorderBrushProperty, border);
        ((TextBlock)cap.Child).SetResourceReference(TextBlock.ForegroundProperty, text);
    }

    public override void OnShown()
    {
        // A thread filter sees each key before WPF does, so a focused button never takes Space, Tab or the arrows.
        ComponentDispatcher.ThreadFilterMessage += Filter;
        _window = Application.Current.MainWindow;
        if (_window is not null) _window.Deactivated += OnDeactivated;
    }

    public override void OnHidden()
    {
        ComponentDispatcher.ThreadFilterMessage -= Filter;
        if (_window is not null) _window.Deactivated -= OnDeactivated;
        _window = null;
        ReleaseAll();
    }

    /// <summary>Windows sends no key-up to a window that lost focus (Win key, Alt+Tab), so held keys are let go here.</summary>
    private void OnDeactivated(object? sender, EventArgs e) => ReleaseAll();

    private void ReleaseAll()
    {
        foreach (var id in _held.ToList())
        {
            _held.Remove(id);
            _keys.Release(id, _clock.Elapsed);
            if (_caps.TryGetValue(id, out var cap)) Paint(cap, "DoneBrush", _keys.BadPresses(id) > 0 ? "BadBrush" : "DoneBrush", "TextBrush");
        }
        Show();
    }

    private const int WmKeyDown = 0x0100, WmKeyUp = 0x0101, WmSysKeyDown = 0x0104, WmSysKeyUp = 0x0105;
    private const int VkF4 = 0x73;
    private Window? _window;
    private bool _caseClosed;

    private void Filter(ref MSG m, ref bool handled)
    {
        if (m.message is not (WmKeyDown or WmKeyUp or WmSysKeyDown or WmSysKeyUp)) return;
        // Only keys for the main window: dialogs and the gear menu keep their normal keys.
        if (Host.Source is not { } source || m.hwnd != source.Handle) return;
        var vk = (int)m.wParam;
        var bits = (long)m.lParam;
        var scan = (int)((bits >> 16) & 0xFF);
        var extended = ((bits >> 24) & 1) != 0;
        var id = KeyboardLayout.IdFor(vk, scan, extended);
        if (m.message is WmKeyDown or WmSysKeyDown) Down(id); else Up(id);
        // Alt+F4 still closes the program; every other key is only for the test.
        var alt = ((bits >> 29) & 1) != 0;
        handled = !(alt && vk == VkF4);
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
        _count.Text = $"{_tested.Count(_caps.ContainsKey)} of {_map.Keys.Count}";
        _rollover.Text = _maxHeld.ToString();
        var verdict = _keys.Overall;
        _chatterTag.Content = Ui.Tag(verdict);
        var suspects = _keys.Suspects.Select(id => KeyboardLayout.Find(id)?.Label is { Length: > 0 } l ? l : "Space").ToList();
        _chatterNote.Text = suspects.Count == 0 ? "" : "On: " + string.Join(", ", suspects);
        Results.Keyboard = verdict;
        if (!_caseClosed && _map.Keys.All(k => _tested.Contains(k.Id)) && _held.Count == 0)
        {
            _caseClosed = true;
            Host.Say("Every key has alibi. Case closed, da.");
        }
    }

    private void Reset()
    {
        _caseClosed = false;
        _keys.Reset();
        _tested.Clear();
        _maxHeld = _held.Count;
        foreach (var cap in _caps.Values) Paint(cap, "InputBrush", "LineBrush", "TextBrush");
        Show();
    }
}
