using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
        "office mice 125 Hz. A rate between two normal values can mean a weak wireless signal or a busy USB port.\n\n" +
        "Aim Check: the real DPI of the sensor, whether the pointer moves when nobody touches the mouse, and whether the " +
        "mouse straightens your lines (angle snapping).";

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
        // The pad keeps the mouse while a button is held, so a button let go outside the pad still counts as let go.
        pad.LostMouseCapture += (_, _) => ReleaseHeld();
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
        _stillProgress.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
        _stillProgress.SetResourceReference(Control.BackgroundProperty, "InputBrush");
        _stillProgress.BorderThickness = new Thickness(0);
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
        return Ui.Stack(grid, BuildAim());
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

    private readonly HashSet<string> _held = new();

    private void OnDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (NameOf(e.ChangedButton) is not { } name) return;
        if (sender is UIElement pad && !pad.IsMouseCaptured) pad.CaptureMouse();
        _held.Add(name);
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
        LetGo(name, TimeSpan.FromMilliseconds(e.Timestamp));
        if (_held.Count == 0 && sender is UIElement { IsMouseCaptured: true } pad) pad.ReleaseMouseCapture();
    }

    private void LetGo(string name, TimeSpan time)
    {
        if (!_held.Remove(name)) return;
        _clicks.Release(name, time);
        var (box, count, _) = _buttons[name];
        box.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        foreach (var t in Texts(box)) t.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        count.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
    }

    /// <summary>
    /// The pad lost the mouse (Alt+Tab, Windows key, a pop-up) while a button was held: Windows sends no "up" then,
    /// so the button is let go here. Else the next press of that button would not count.
    /// </summary>
    private void ReleaseHeld()
    {
        var now = TimeSpan.FromMilliseconds(Environment.TickCount); // same clock as the mouse event times
        foreach (var name in _held.ToList()) LetGo(name, now);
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
        ReleaseHeld();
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

    // Angle snapping is a mouse setting, not a fault, so it does not change the mouse's verdict.
    private void Publish() => Results.Mouse = Combine(_clicks.Overall, _rate.Verdict, _stillVerdict);

    // ---------- Aim Check ----------

    private enum AimStep { None, DpiMoving, StillWait, StillMeasure, LineReady, LineDrawing }

    private AimStep _step;
    private int _stillReports, _stillCounts;
    private int _distance;
    private readonly DpiTracker _dpiRun = new();
    private readonly List<double> _dpiRuns = new();
    private TimeSpan _stepStart;
    private Verdict _stillVerdict;
    private readonly List<(int Dx, int Dy)> _line = new();
    private readonly TextBlock _dpiNote = Ui.Muted("");
    private readonly TextBlock _dpiValue = Ui.Text("–", 15);
    private readonly TextBlock _dpiRunsText = Ui.Text("–", 14);
    private readonly TextBlock _markStart = Ui.Text("", 14), _markEnd = Ui.Text("", 14);
    private readonly TextBlock _stripText = Ui.Text("", 14), _stripEnd = Ui.Muted("", 13);
    private Border? _strip;

    /// <summary>For each distance: where the mouse starts, and where it stops (step 1 and step 3 on the card).</summary>
    private static readonly (string Start, string End, string Mark)[] Marks =
    {
        ("Lay a ruler on the desk. Put the left edge of the mouse at 0.", "Slide the mouse right until that edge is at 10 cm. Let go.", "10 cm"),
        ("Lay a ruler on the desk. Put the left edge of the mouse at 0.", "Slide the mouse right until that edge is at 4 inches. Let go.", "4 in"),
        ("Lay a bank card on the desk, long side toward you. Put the left edge of the mouse at the card's left end.",
         "Slide the mouse right until that edge is at the card's right end. Let go.", "card end"),
    };
    private readonly TextBlock _stillNote = Ui.Muted("");
    private readonly ContentControl _stillTag = new() { Content = Ui.Tag(Verdict.NotTested) };
    private readonly ProgressBar _stillProgress = new() { Height = 6, Maximum = 1, Margin = new Thickness(0, 6, 0, 8), Visibility = Visibility.Collapsed };
    private readonly TextBlock _snapNote = Ui.Muted("");
    private readonly TextBlock _snapValue = Ui.Text("–", 15);
    private readonly System.Windows.Shapes.Polyline _path = new() { StrokeThickness = 2 };
    private readonly Canvas _pathBox = new() { Height = 90, ClipToBounds = true };

    private FrameworkElement BuildAim()
    {
        var distances = new WrapPanel { Margin = new Thickness(0, 4, 0, 6) };
        for (var i = 0; i < AimCheck.Distances.Length; i++)
        {
            var index = i;
            var option = new RadioButton { Content = AimCheck.Distances[i].Name, GroupName = "aimdistance", IsChecked = i == _distance,
                Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(12, 6, 12, 6) };
            option.SetResourceReference(FrameworkElement.StyleProperty, "TabButton");
            option.Checked += (_, _) => { _distance = index; ShowMarks(); };
            distances.Children.Add(option);
        }
        ShowMarks();
        var dpi = Section("Real DPI",
            "How many counts the sensor sends per inch, measured on your desk. If the number is far from what the mouse box " +
            "or the maker's app says, the DPI setting did not stick or the sensor is off.\n\n" +
            "Tips: watch the edge of the mouse on the ruler, not the pointer on the screen. The pointer can go anywhere, " +
            "also off the window. Keep the mouse flat on the desk and slide in a straight line. Windows pointer speed and " +
            "\"Enhance pointer precision\" do not change the result. Only the mouse that moves the most counts, so a touchpad does not get in the way.",
            Ui.Muted("Measure with:", 13), distances,
            Step("1", _markStart), Step("2", Ui.Text("Press and hold the left button on the strip below.", 14)), Step("3", _markEnd),
            BuildStrip(),
            Ui.Fact("Measured", _dpiValue), Ui.Fact("Runs", _dpiRunsText), _dpiNote,
            Ui.Buttons(Ui.Button("Start Over", ClearDpi)));

        var still = Section("Shaky Tracking",
            "A good sensor on a mouse pad sends nothing when nobody touches it. Movement then comes from dust or a hair on the " +
            "sensor, a shiny or glass desk, or a weak sensor.",
            Ui.Fact("Result", _stillTag), _stillProgress, _stillNote,
            Ui.Buttons(Ui.Button("Start Still Test", StartStill)));

        _path.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "AccentBrush");
        _pathBox.Children.Add(_path);
        var pathFrame = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Child = _pathBox, Margin = new Thickness(0, 2, 0, 10) };
        pathFrame.SetResourceReference(Border.BackgroundProperty, "InputBrush");
        pathFrame.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        var snap = Section("Angle Snapping",
            "Some mice straighten lines that are almost level. It can help to draw, but it fights your aim in games. " +
            "Nobody can draw a perfectly level line by hand, so a line that comes out perfectly level means snapping is on. " +
            "Snapping is a setting (often in the maker's app), not a fault.",
            pathFrame, Ui.Fact("Snapping", _snapValue), _snapNote,
            Ui.Buttons(Ui.Button("Start Line Test", StartLine)));

        // Three columns when wide, one under the other when narrow (rows only as tall as their content).
        var columns = new Grid();
        var parts = new[] { dpi, still, snap };
        foreach (var part in parts) columns.Children.Add(part);
        void Arrange(bool wide)
        {
            columns.ColumnDefinitions.Clear();
            columns.RowDefinitions.Clear();
            for (var i = 0; i < 3; i++)
            {
                if (wide) columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                else columns.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Grid.SetColumn(parts[i], wide ? i : 0);
                Grid.SetRow(parts[i], wide ? 0 : i);
            }
        }
        Arrange(false);
        columns.SizeChanged += (_, e) => { if (e.WidthChanged) Arrange(e.NewSize.Width >= 1000); };
        var card = Ui.Card(Ui.Stack(Ui.CardTitle("Aim Check", "Three sensor tests. They read the raw counts the mouse sends, before Windows " +
                                                              "pointer speed or \"Enhance pointer precision\"."), columns));
        card.Margin = new Thickness(0, 0, 0, 16);
        return card;
    }

    private static FrameworkElement Section(string title, string details, params UIElement[] children)
    {
        var head = Ui.WithInfo(Ui.Text(title, 16), details);
        head.Margin = new Thickness(0, 4, 0, 8);
        var all = new UIElement[children.Length + 1];
        all[0] = head;
        children.CopyTo(all, 1);
        return Ui.Stack(all).WithMargin(0, 0, 20, 12);
    }

    /// <summary>A numbered step: a small number box and one short line.</summary>
    private static FrameworkElement Step(string number, TextBlock text)
    {
        var n = Ui.Text(number, 13, "AccentBrush");
        n.ClearValue(TextBlock.LineHeightProperty);
        n.HorizontalAlignment = HorizontalAlignment.Center;
        n.VerticalAlignment = VerticalAlignment.Center;
        var box = new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(11), BorderThickness = new Thickness(1),
            Child = n, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Top };
        box.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
        var grid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        Grid.SetColumn(text, 1);
        grid.Children.Add(box);
        grid.Children.Add(text);
        return grid;
    }

    /// <summary>
    /// The strip where a run starts: press and hold the left button on it, slide, let go. It keeps the mouse while the
    /// button is held, so letting go anywhere ends the run and clicks nothing else on the page.
    /// </summary>
    private Border BuildStrip()
    {
        var start = Ui.Muted("0", 13);
        start.VerticalAlignment = VerticalAlignment.Center;
        _stripText.TextAlignment = TextAlignment.Center;
        _stripText.VerticalAlignment = _stripEnd.VerticalAlignment = VerticalAlignment.Center;
        _stripText.Margin = new Thickness(10, 0, 10, 0);
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(_stripText, 1);
        Grid.SetColumn(_stripEnd, 2);
        grid.Children.Add(start);
        grid.Children.Add(_stripText);
        grid.Children.Add(_stripEnd);
        var strip = new Border { MinHeight = 56, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(2), Padding = new Thickness(12, 8, 12, 8),
            Child = grid, Margin = new Thickness(0, 2, 0, 12), Cursor = Cursors.SizeWE, Focusable = true };
        strip.SetResourceReference(Border.BackgroundProperty, "InputBrush");
        strip.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
        strip.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;
            StartDpiRun();
            if (_step == AimStep.DpiMoving) strip.CaptureMouse();
        };
        strip.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            if (_step == AimStep.DpiMoving) FinishDpi();
            else if (strip.IsMouseCaptured) strip.ReleaseMouseCapture();
        };
        strip.LostMouseCapture += (_, _) => { if (_step == AimStep.DpiMoving) FinishDpi(); };
        strip.ContextMenuOpening += (_, e) => e.Handled = true;
        ShowStripReady();
        _strip = strip;
        return strip;
    }

    private void ShowMarks()
    {
        var (start, end, mark) = Marks[_distance];
        _markStart.Text = start;
        _markEnd.Text = end;
        _stripEnd.Text = mark;
    }

    private void ShowStripReady() => _stripText.Text = "Press and hold here, then slide right ▸";

    private void StartDpiRun()
    {
        if (_step != AimStep.None) return; // another test is running, or this run started already
        _dpiRun.Clear();
        _step = AimStep.DpiMoving;
        _stripText.Text = $"Sliding... let go at {Marks[_distance].Mark}.";
        _dpiNote.Text = "";
        if (_dpiRuns.Count == 0) Host.Say("Measure twice, accuse once.");
    }

    private void ClearDpi()
    {
        _dpiRuns.Clear();
        _dpiValue.Text = _dpiRunsText.Text = "–";
        _dpiValue.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        _dpiNote.Text = "";
    }

    private void StartStill()
    {
        _step = AimStep.StillWait;
        _stepStart = _clock.Elapsed;
        _stillReports = _stillCounts = 0;
        _stillTag.Content = Ui.Tag(Verdict.NotTested);
        _stillProgress.Value = 0;
        _stillProgress.Visibility = Visibility.Visible;
        _stillNote.Text = "Let go of the mouse now and do not touch the desk...";
        Host.Say("Hands up. Step away from mouse.");
    }

    private void StartLine()
    {
        _step = AimStep.LineReady;
        _line.Clear();
        _path.Points.Clear();
        _snapValue.Text = "–";
        _snapNote.Text = "Press and hold the left button, draw one slow line from left to right, as level as you can, then let go.";
    }

    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();

    private void OnRaw(RawReport r)
    {
        switch (_step)
        {
            // The run starts on the raw button report (before the window hears of the click), so no count is lost.
            case AimStep.None when r.LeftDown && _strip is { IsMouseOver: true }:
                StartDpiRun();
                break;
            case AimStep.DpiMoving:
                _dpiRun.Add(r.Device, r.Dx, r.Dy);
                if (r.LeftUp) FinishDpi();
                break;
            case AimStep.StillMeasure when r.Dx != 0 || r.Dy != 0:
                _stillReports++;
                _stillCounts += Math.Abs(r.Dx) + Math.Abs(r.Dy);
                break;
            case AimStep.LineReady when r.LeftDown:
                _step = AimStep.LineDrawing;
                _line.Clear();
                _path.Points.Clear();
                _path.Points.Add(new Point(0, 0));
                _penX = _penY = 0;
                _bounds = new Rect(0, 0, 0, 0);
                break;
            case AimStep.LineDrawing:
                if (r.Dx != 0 || r.Dy != 0)
                {
                    _line.Add((r.Dx, r.Dy));
                    _penX += r.Dx;
                    _penY += r.Dy;
                    // The picture gets a point every few counts (a fast mouse sends up to 8000 reports per second).
                    var last = _path.Points[^1];
                    if (Math.Abs(_penX - last.X) + Math.Abs(_penY - last.Y) >= 3)
                    {
                        var point = new Point(_penX, _penY);
                        _path.Points.Add(point);
                        _bounds.Union(point);
                        _pathDirty = true;
                    }
                }
                if (r.LeftUp)
                {
                    _path.Points.Add(new Point(_penX, _penY));
                    _bounds.Union(new Point(_penX, _penY));
                    FitPath();
                    FinishLine();
                }
                break;
        }
    }

    /// <summary>Most runs kept for the average. Older runs drop off.</summary>
    private const int MaxRuns = 5;

    private void FinishDpi()
    {
        _step = AimStep.None;
        if (_strip is { IsMouseCaptured: true }) _strip.ReleaseMouseCapture();
        ShowStripReady();
        var run = _dpiRun.Finish(AimCheck.Distances[_distance].Cm);
        Log.Info("mouse", $"DPI run {run.Counts} counts over {AimCheck.Distances[_distance].Cm} cm: {run.Problem} {run.Dpi:0}");
        if (run.Problem == DpiProblem.TooShort)
        {
            _dpiNote.Text = $"The move was too short. Slide the whole way to {Marks[_distance].Mark} before you let go.";
            return;
        }
        if (run.Problem == DpiProblem.NotStraight)
        {
            _dpiNote.Text = "The mouse went up and down too much. Slide it in a straight line along the ruler and try again.";
            return;
        }
        _dpiRuns.Add(run.Dpi);
        if (_dpiRuns.Count > MaxRuns) _dpiRuns.RemoveAt(0);
        if (AimCheck.Average(_dpiRuns) is not { } avg) return;
        _dpiValue.Text = $"{avg.Average:N0} DPI (about {avg.Nearest})";
        _dpiRunsText.Text = string.Join("  ·  ", _dpiRuns.Select(d => d.ToString("N0")));
        var steady = avg.SpreadPercent <= AimCheck.SteadySpread;
        _dpiValue.SetResourceReference(TextBlock.ForegroundProperty, _dpiRuns.Count >= 2 && !steady ? "WarnBrush" : "TextBrush");
        _dpiNote.Text = _dpiRuns.Count < 3
            ? $"Good. Slide {3 - _dpiRuns.Count} more time{(_dpiRuns.Count == 2 ? "" : "s")}: the average of 3 runs is more exact."
            : steady
                ? "Steady result. If it is far from the DPI in the maker's app, the setting did not stick."
                : "The runs are far apart. Check that the mouse starts at 0 and stops on the end mark each time.";
        if (_dpiRuns.Count == 3) Host.Say(steady ? $"{avg.Nearest} DPI. Sensor tells truth, I think." : "Stories do not match. Measure again, da.");
    }

    private void FinishLine()
    {
        _step = AimStep.None;
        if (AimCheck.Snapping(_line) is { } result)
        {
            var on = result.Verdict == Verdict.Suspect;
            _snapValue.Text = on ? "Probably ON" : "Off";
            _snapValue.SetResourceReference(TextBlock.ForegroundProperty, on ? "WarnBrush" : "OkBrush");
            _snapNote.Text = on
                ? "Your line came out perfectly level. Draw again slowly to be sure. You can turn snapping off in the mouse maker's app."
                : "Your line has the small wobbles of a real hand. The mouse does not straighten it.";
            Log.Info("mouse", $"Angle snapping {(on ? "on" : "off")} (ratio {result.Ratio:0.000})");
            Host.Say(on ? "Line is too perfect. Nobody is this perfect. Suspicious." : "Line wobbles like honest hand. Good.");
        }
        else _snapNote.Text = "The line was too short or went up and down. Draw a longer line from left to right.";
    }

    private double _penX, _penY;
    private Rect _bounds;
    private bool _pathDirty;

    /// <summary>Scales the drawn line into the box, keeping its shape (same scale both ways). Runs 10 times per second.</summary>
    private void FitPath()
    {
        _pathDirty = false;
        double minX = _bounds.Left, maxX = _bounds.Right, minY = _bounds.Top, maxY = _bounds.Bottom;
        var w = Math.Max(1, _pathBox.ActualWidth - 16);
        var h = Math.Max(1, _pathBox.ActualHeight - 16);
        var scale = Math.Min(w / Math.Max(1, maxX - minX), h / Math.Max(1, maxY - minY));
        scale = Math.Min(scale, w / Math.Max(200, maxX - minX)); // a short line stays short
        _path.RenderTransform = new System.Windows.Media.MatrixTransform(scale, 0, 0, scale,
            8 - minX * scale, 8 + (h - (maxY - minY) * scale) / 2 - minY * scale);
        _path.StrokeThickness = 2 / scale;
    }

    private void AimTick()
    {
        if (_pathDirty) FitPath();
        if (_step == AimStep.DpiMoving) _stripText.Text = $"Sliding... {_dpiRun.Counts:N0} counts. Let go at {Marks[_distance].Mark}.";
        var elapsed = _clock.Elapsed - _stepStart;
        if (_step == AimStep.StillWait && elapsed >= TimeSpan.FromSeconds(2))
        {
            _step = AimStep.StillMeasure;
            _stepStart = _clock.Elapsed;
            _stillNote.Text = "Measuring. Do not touch the mouse or the desk...";
        }
        else if (_step == AimStep.StillMeasure)
        {
            _stillProgress.Value = Math.Min(1, elapsed.TotalSeconds / 5);
            if (elapsed < TimeSpan.FromSeconds(5)) return;
            _step = AimStep.None;
            _stillVerdict = AimCheck.StillTest(_stillReports, _stillCounts);
            _stillTag.Content = Ui.Tag(_stillVerdict);
            _stillProgress.Visibility = Visibility.Collapsed;
            _stillNote.Text = _stillVerdict switch
            {
                Verdict.Clean => "The mouse sent nothing while nobody touched it.",
                Verdict.Suspect => "A small movement. A desk bump can do this: test again.",
                _ => $"The mouse moved by itself ({_stillReports} reports). Clean the sensor and try a mouse pad.",
            };
            Log.Info("mouse", $"Still test {_stillReports} reports, {_stillCounts} counts");
            Host.Say(_stillVerdict == Verdict.Clean ? "Mouse sits still. Good citizen." : "Mouse moves when nobody looks. Is ghost?");
            Publish();
        }
    }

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
                _raw.Report += OnRaw;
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
        _refresh.Tick += (_, _) => { UpdateRate(); AimTick(); };
        _refresh.Start();
    }

    public override void OnHidden()
    {
        _raw?.Dispose();
        _raw = null;
        _refresh?.Stop();
        // A test that was waiting for the mouse stops when the page closes.
        if (_step != AimStep.None)
        {
            _step = AimStep.None;
            _stillProgress.Visibility = Visibility.Collapsed;
            _dpiNote.Text = _stillNote.Text = _snapNote.Text = "";
            if (_strip is { IsMouseCaptured: true }) _strip.ReleaseMouseCapture();
            ShowStripReady();
        }
    }
}
