using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using InputInspector.App.Native;
using InputInspector.App.Services;
using InputInspector.Core.Checks;

namespace InputInspector.App.Views;

/// <summary>Click test (every button, double clicks, wheel) and polling rate.</summary>
public sealed class MousePage(IPageHost host) : CheckPage(host)
{
    public override string Name => "Mouse";
    public override string Glyph => Ui.MouseGlyph;
    protected override string Line => "Click each button on the pad, then move the mouse in fast circles.";
    protected override string Details =>
        "Click test: each button lights up while you hold it. A worn switch sometimes sends two clicks when you click " +
        "once (a double click by itself). Input Inspector counts those.\n\n" +
        "Polling rate: how many times per second the mouse tells Windows where it is. Most gaming mice use 1000 Hz, " +
        "office mice 125 Hz. A rate between two normal values can mean a weak wireless signal or a busy USB port.";

    private static readonly (MouseButton Button, string Name)[] ButtonList =
    {
        (MouseButton.Left, "Left"), (MouseButton.Right, "Right"), (MouseButton.Middle, "Middle"),
        (MouseButton.XButton1, "Back"), (MouseButton.XButton2, "Forward"),
    };

    private readonly ChatterDetector _clicks = new(ChatterDetector.MouseGap);
    private readonly PollingRate _rate = new();
    private readonly Dictionary<string, (Border Box, TextBlock Count, ContentControl Tag)> _buttons = new();
    private readonly TextBlock _wheel = Ui.Text("Up 0   Down 0", 15);
    private readonly TextBlock _hz = Ui.Text("–", 34);
    private readonly TextBlock _rateNote = Ui.Muted("Move the mouse to start.");
    private readonly ProgressBar _progress = new() { Height = 6, Maximum = 1, Margin = new Thickness(0, 10, 0, 12) };
    private readonly ContentControl _rateTag = new();
    private int _wheelUp, _wheelDown;
    private RawMouse? _raw;
    private System.Windows.Threading.DispatcherTimer? _refresh;

    protected override FrameworkElement Build()
    {
        // Click pad: a big area that takes every button and the wheel, with one light per button.
        var lights = new WrapPanel();
        foreach (var (_, name) in ButtonList) lights.Children.Add(ButtonLight(name));
        var padText = Ui.Muted("Click here", 16);
        padText.HorizontalAlignment = HorizontalAlignment.Center;
        padText.VerticalAlignment = VerticalAlignment.Center;
        var pad = new Border { Height = 150, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(2), Child = padText,
            Margin = new Thickness(0, 0, 0, 16), Cursor = Cursors.Cross, Focusable = true };
        pad.SetResourceReference(Border.BackgroundProperty, "InputBrush");
        pad.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        pad.MouseDown += OnDown;
        pad.MouseUp += OnUp;
        pad.MouseWheel += OnWheel;
        pad.ContextMenuOpening += (_, e) => e.Handled = true;

        var clickCard = Ui.Card(Ui.Stack(
            Ui.CardTitle("Click Test", "Click each button a few times, at your normal speed. Fast double clicks are fine: " +
                                        "a double click by itself shows up as two presses much closer together than a person can click."),
            pad, lights,
            Ui.Fact("Scroll wheel", _wheel, "Roll the wheel both ways on the pad. If it jumps the wrong way, the wheel sensor may be dirty."),
            Ui.Buttons(Ui.Button("Start Over", ResetClicks))));

        _progress.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
        _progress.SetResourceReference(Control.BackgroundProperty, "InputBrush");
        _progress.BorderThickness = new Thickness(0);
        var rateCard = Ui.Card(Ui.Stack(
            Ui.CardTitle("Polling Rate", "Move the mouse in fast, steady circles anywhere over this window for about 3 seconds. " +
                                          "Slow or stop-and-go movement gives a lower number, so it is not counted."),
            _hz, _rateNote, _progress, _rateTag.WithMargin(0, 0, 0, 14),
            Ui.Buttons(Ui.Button("Measure Again", ResetRate))));

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        grid.Children.Add(clickCard);
        grid.Children.Add(rateCard);
        grid.SizeChanged += (_, e) => Flow(grid, clickCard, rateCard, e.NewSize.Width >= 900);
        Flow(grid, clickCard, rateCard, true);
        UpdateRate();
        return grid;
    }

    /// <summary>Side by side in a wide window, under each other in a narrow one.</summary>
    internal static void Flow(Grid grid, FrameworkElement a, FrameworkElement b, bool wide)
    {
        grid.RowDefinitions.Clear();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetColumn(a, 0); Grid.SetRow(a, 0); Grid.SetColumnSpan(a, wide ? 1 : 2);
        Grid.SetColumn(b, wide ? 1 : 0); Grid.SetRow(b, wide ? 0 : 1); Grid.SetColumnSpan(b, wide ? 1 : 2);
        a.Margin = new Thickness(0, 0, wide ? 16 : 0, 16);
        b.Margin = new Thickness(0, 0, 0, 16);
    }

    private Border ButtonLight(string name)
    {
        var count = Ui.Muted("0 clicks", 12);
        // The result tag shows only after the first click, so five "not tested" tags do not repeat the same news.
        var tag = new ContentControl { Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed };
        var box = new Border
        {
            MinWidth = 120, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = new Thickness(10, 8, 10, 10),
            Margin = new Thickness(0, 0, 8, 8), Child = Ui.Stack(Ui.Text(name, 15), count, tag),
        };
        box.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        box.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        _buttons[name] = (box, count, tag);
        return box;
    }

    private static string? NameOf(MouseButton button) => ButtonList.FirstOrDefault(b => b.Button == button).Name;

    private void OnDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (NameOf(e.ChangedButton) is not { } name) return;
        var bad = _clicks.Press(name, TimeSpan.FromMilliseconds(e.Timestamp));
        if (bad) Log.Info("mouse", $"Double press on {name}");
        var (box, _, _) = _buttons[name];
        box.SetResourceReference(Border.BackgroundProperty, "LitBrush");
        foreach (var t in Texts(box)) t.SetResourceReference(TextBlock.ForegroundProperty, "OnLitBrush");
        Show(name);
    }

    private void OnUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (NameOf(e.ChangedButton) is not { } name) return;
        _clicks.Release(name, TimeSpan.FromMilliseconds(e.Timestamp));
        var (box, count, _) = _buttons[name];
        box.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        foreach (var t in Texts(box)) t.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        count.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
    }

    private static IEnumerable<TextBlock> Texts(Border box) => ((StackPanel)box.Child).Children.OfType<TextBlock>();

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        e.Handled = true;
        if (e.Delta > 0) _wheelUp++; else _wheelDown++;
        _wheel.Text = $"Up {_wheelUp}   Down {_wheelDown}";
    }

    private void Show(string name)
    {
        var (_, count, tag) = _buttons[name];
        var presses = _clicks.Presses(name);
        var bad = _clicks.BadPresses(name);
        count.Text = (presses == 1 ? "1 click" : $"{presses} clicks") + (bad > 0 ? $", {bad} double" : "");
        tag.Content = Ui.Tag(_clicks.VerdictFor(name));
        tag.Visibility = Visibility.Visible;
        Publish();
    }

    private void ResetClicks()
    {
        _clicks.Reset();
        _wheelUp = _wheelDown = 0;
        _wheel.Text = "Up 0   Down 0";
        foreach (var name in _buttons.Keys)
        {
            _buttons[name].Count.Text = "0 clicks";
            _buttons[name].Tag.Content = null;
            _buttons[name].Tag.Visibility = Visibility.Collapsed;
        }
        Publish();
    }

    private void ResetRate()
    {
        _rate.Reset();
        UpdateRate();
        Publish();
    }

    private void UpdateRate()
    {
        _progress.Value = _rate.Progress;
        if (_rate.HasResult)
        {
            _hz.Text = $"{_rate.Nearest} Hz";
            _rateNote.Text = Math.Abs(_rate.Measured - _rate.Nearest) < 1 ? "Measured." : $"Measured {_rate.Measured:0} Hz.";
        }
        else
        {
            _hz.Text = _rate.Measured > 0 ? $"{_rate.Measured:0} Hz" : "–";
            _rateNote.Text = _rate.Progress > 0 ? "Keep moving..." : "Move the mouse to start.";
        }
        _rateTag.Content = Ui.Tag(_rate.Verdict);
    }

    private void Publish() => Results.Mouse = Combine(_clicks.Overall, _rate.Verdict);

    /// <summary>The worst result of the tests that were done (a test not done does not count).</summary>
    internal static Verdict Combine(params Verdict[] verdicts)
    {
        var done = verdicts.Where(v => v != Verdict.NotTested).ToList();
        return done.Count == 0 ? Verdict.NotTested : done.Aggregate(VerdictText.Worst);
    }

    public override void OnShown()
    {
        if (Host.Source is { } source)
        {
            try
            {
                _raw = new RawMouse(source);
                _raw.Moved += t =>
                {
                    var had = _rate.HasResult;
                    _rate.Report(t);
                    if (_rate.HasResult && !had)
                    {
                        Log.Info("mouse", $"Polling rate {_rate.Nearest} Hz (measured {_rate.Measured:0})");
                        Host.Say(_rate.Verdict == Verdict.Clean ? $"{_rate.Nearest} Hz. Mouse has clean heartbeat." : "Heartbeat is irregular. Is suspicious, da.");
                        Publish();
                    }
                };
            }
            catch (InvalidOperationException ex) { Log.Warn("mouse", ex.Message); }
        }
        // The numbers update 10 times per second, not on every report (up to 8000 per second).
        _refresh = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _refresh.Tick += (_, _) => UpdateRate();
        _refresh.Start();
    }

    public override void OnHidden()
    {
        _raw?.Dispose();
        _raw = null;
        _refresh?.Stop();
    }
}
