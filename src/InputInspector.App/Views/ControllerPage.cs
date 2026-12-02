using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using InputInspector.App.Native;
using InputInspector.App.Services;
using InputInspector.Core.Checks;

namespace InputInspector.App.Views;

/// <summary>Xbox-type controllers: buttons, sticks, triggers, a stick drift check and a short rumble test.</summary>
public sealed class ControllerPage(IPageHost host) : CheckPage(host)
{
    public override string Name => "Controller";
    public override string Glyph => Ui.ControllerGlyph;
    protected override string Line => "Press every button and move both sticks.";
    protected override string Details =>
        "This version reads Xbox-type controllers (XInput), which covers most PC controllers. " +
        "A PlayStation or Switch controller shows up here only when a program on your PC makes it act like an Xbox controller.\n\n" +
        "Stick drift: a stick that reports movement while nobody touches it. Games then move or turn by themselves.";

    private const double StickSize = 130;
    private readonly DispatcherTimer _poll = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly ContentControl _body = new();
    private readonly WrapPanel _slots = new() { Margin = new Thickness(0, 0, 0, 12) };
    private readonly Dictionary<ushort, Border> _lights = new();
    private readonly HashSet<ushort> _tested = new();
    private readonly TextBlock _buttonCount = Ui.Text($"0 of {XInput.ButtonNames.Length}", 15);
    private readonly (Ellipse Dot, TranslateTransform Move) _left = StickDot(), _right = StickDot();
    private readonly Border _lt = TriggerFill(), _rt = TriggerFill();
    private readonly ContentControl _driftLeft = new(), _driftRight = new();
    private readonly TextBlock _driftNote = Ui.Muted("");
    private readonly StickDrift _drift = new();
    private FrameworkElement? _padView, _emptyView;
    private int _slot = -1;
    private int _connectedMask = -1;
    private DateTime _driftStart, _rumbleStop;
    private bool _measuring;

    protected override FrameworkElement Build()
    {
        _poll.Tick += (_, _) => Poll();
        _padView = BuildPad();
        _emptyView = Ui.Card(Ui.Stack(
            Ui.Icon(Ui.ControllerGlyph, 40, "SteelBrush").WithMargin(0, 0, 0, 12),
            Ui.Text("No controller found.", 18),
            Ui.WithInfo(Ui.Muted("Plug it in with a cable, or turn it on and pair it with Windows.", 14),
                "Wireless controllers need their receiver or Bluetooth pairing. Windows: Settings > Bluetooth and devices. " +
                "Input Inspector checks again every second.").WithMargin(0, 6, 0, 0)));
        _body.Content = _emptyView;
        ShowDrift();
        return Ui.Stack(_slots, _body);
    }

    private FrameworkElement BuildPad()
    {
        var buttons = new WrapPanel();
        foreach (var (bit, name) in XInput.ButtonNames)
        {
            var label = Ui.Text(name, 13);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            var light = new Border { Width = 62, Height = 40, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 8, 8), Child = label };
            label.VerticalAlignment = VerticalAlignment.Center;
            Paint(light, "InputBrush", "LineBrush", "TextBrush");
            _lights[bit] = light;
            buttons.Children.Add(light);
        }

        var sticks = new WrapPanel();
        sticks.Children.Add(StickBox("Left stick", _left));
        sticks.Children.Add(StickBox("Right stick", _right));
        sticks.Children.Add(TriggerBox("LT", _lt));
        sticks.Children.Add(TriggerBox("RT", _rt));

        var test = Ui.Card(Ui.Stack(Ui.CardTitle("Buttons and Sticks"), sticks.WithMargin(0, 0, 0, 12), buttons,
            Ui.Fact("Buttons tested", _buttonCount).WithMargin(0, 8, 0, 0)));

        var drift = Ui.Card(Ui.Stack(
            Ui.CardTitle("Stick Drift", "Put the controller down and do not touch it. Input Inspector reads both sticks for 3 seconds. " +
                                         "Under 5 % off center is clean; most games ignore up to about 10 %."),
            Ui.Fact("Left stick", _driftLeft), Ui.Fact("Right stick", _driftRight), _driftNote.WithMargin(0, 0, 0, 12),
            Ui.Buttons(Ui.Button("Check Drift", StartDrift, primary: true))));

        var rumble = Ui.Card(Ui.Stack(
            Ui.CardTitle("Rumble", "Each button runs one motor for one second. The left motor is the strong, deep one."),
            Ui.Buttons(Ui.Button("Rumble Left", () => Rumble(1, 0)), Ui.Button("Rumble Right", () => Rumble(0, 1)))));

        var side = Ui.Stack(drift, rumble);
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(3, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        grid.Children.Add(test);
        grid.Children.Add(side);
        grid.SizeChanged += (_, e) => MousePage.Flow(grid, test, side, e.NewSize.Width >= 900);
        MousePage.Flow(grid, test, side, true);
        foreach (var card in side.Children.OfType<FrameworkElement>()) card.Margin = new Thickness(0, 0, 0, 16);
        return grid;
    }

    private static (Ellipse, TranslateTransform) StickDot()
    {
        var move = new TranslateTransform();
        var dot = new Ellipse { Width = 22, Height = 22, RenderTransform = move };
        dot.SetResourceReference(Shape.FillProperty, "AccentBrush");
        return (dot, move);
    }

    private static FrameworkElement StickBox(string name, (Ellipse Dot, TranslateTransform Move) stick)
    {
        var ring = new Ellipse { Width = StickSize, Height = StickSize, StrokeThickness = 2 };
        ring.SetResourceReference(Shape.StrokeProperty, "LineBrush");
        ring.SetResourceReference(Shape.FillProperty, "InputBrush");
        var cross = new Grid { Width = StickSize, Height = StickSize };
        cross.Children.Add(ring);
        foreach (var horizontal in new[] { true, false })
        {
            var line = new Rectangle { Width = horizontal ? StickSize - 20 : 1, Height = horizontal ? 1 : StickSize - 20 };
            line.SetResourceReference(Shape.FillProperty, "LineBrush");
            cross.Children.Add(line);
        }
        cross.Children.Add(stick.Dot);
        return Ui.Stack(cross, Ui.Muted(name).WithMargin(0, 6, 0, 0)).WithMargin(0, 0, 24, 8);
    }

    private static Border TriggerFill()
    {
        var fill = new Border { VerticalAlignment = VerticalAlignment.Bottom, Height = 0, CornerRadius = new CornerRadius(3) };
        fill.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
        return fill;
    }

    private static FrameworkElement TriggerBox(string name, Border fill)
    {
        var track = new Border { Width = 26, Height = StickSize, CornerRadius = new CornerRadius(4), BorderThickness = new Thickness(1), Child = fill };
        track.SetResourceReference(Border.BackgroundProperty, "InputBrush");
        track.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        var label = Ui.Muted(name);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        return Ui.Stack(track, label.WithMargin(0, 6, 0, 0)).WithMargin(0, 0, 16, 8);
    }

    private static void Paint(Border b, string background, string border, string text)
    {
        b.SetResourceReference(Border.BackgroundProperty, background);
        b.SetResourceReference(Border.BorderBrushProperty, border);
        ((TextBlock)b.Child).SetResourceReference(TextBlock.ForegroundProperty, text);
    }

    public override void OnShown() => _poll.Start();

    public override void OnHidden()
    {
        _poll.Stop();
        if (_slot >= 0) XInput.Rumble(_slot, 0, 0);
    }

    private void Poll()
    {
        if (Screenshots.Running)
        {
            // The build machine has no controller: show the test card with a still picture, for the layout check.
            _body.Content = _padView;
            _poll.Stop();
            return;
        }
        var states = Enumerable.Range(0, 4).Select(XInput.Read).ToArray();
        var mask = states.Select((s, i) => s.Connected ? 1 << i : 0).Sum();
        if (mask != _connectedMask)
        {
            _connectedMask = mask;
            Log.Info("controller", $"{states.Count(s => s.Connected)} connected");
            if (_slot < 0 || !states[_slot].Connected) _slot = Array.FindIndex(states, s => s.Connected);
            BuildSlots(states);
            _body.Content = _slot >= 0 ? _padView : _emptyView;
            if (_slot >= 0) Host.Say("Controller is here. Now it talks.");
        }
        if (_slot < 0) return;
        var pad = states[_slot];

        foreach (var (bit, light) in _lights)
        {
            var down = pad.IsDown(bit);
            if (down) _tested.Add(bit);
            Paint(light, down ? "LitBrush" : _tested.Contains(bit) ? "DoneBrush" : "InputBrush", down ? "LitBrush" : "LineBrush",
                down ? "OnLitBrush" : "TextBrush");
        }
        _buttonCount.Text = $"{_tested.Count} of {_lights.Count}";
        Move(_left, pad.LeftX, pad.LeftY);
        Move(_right, pad.RightX, pad.RightY);
        _lt.Height = pad.LeftTrigger * (StickSize - 2);
        _rt.Height = pad.RightTrigger * (StickSize - 2);

        if (_measuring) MeasureDrift(pad);
        if (_rumbleStop != default && DateTime.UtcNow >= _rumbleStop)
        {
            XInput.Rumble(_slot, 0, 0);
            _rumbleStop = default;
        }
    }

    private static void Move((Ellipse Dot, TranslateTransform Move) stick, double x, double y)
    {
        var reach = (StickSize - 22) / 2;
        stick.Move.X = x * reach;
        stick.Move.Y = -y * reach;
    }

    private void BuildSlots(PadState[] states)
    {
        _slots.Children.Clear();
        if (states.Count(s => s.Connected) < 2) return;
        for (var i = 0; i < 4; i++)
        {
            if (!states[i].Connected) continue;
            var slot = i;
            var button = new RadioButton { Content = $"Controller {i + 1}", IsChecked = i == _slot, GroupName = "pad", Margin = new Thickness(0, 0, 8, 8) };
            button.SetResourceReference(FrameworkElement.StyleProperty, "TabButton");
            button.Checked += (_, _) =>
            {
                if (_slot >= 0) XInput.Rumble(_slot, 0, 0); // stop the old one first
                _rumbleStop = default;
                _slot = slot;
                _tested.Clear();
            };
            _slots.Children.Add(button);
        }
    }

    private void StartDrift()
    {
        _drift.Reset();
        _driftStart = DateTime.UtcNow;
        _measuring = true;
        _driftNote.Text = "Let go of the controller...";
        Host.Say("Hands off controller. Nobody move.");
    }

    private void MeasureDrift(PadState pad)
    {
        var elapsed = DateTime.UtcNow - _driftStart;
        if (elapsed < TimeSpan.FromSeconds(1)) return; // time to put it down
        if (elapsed < TimeSpan.FromSeconds(4))
        {
            _drift.Add(pad.LeftX, pad.LeftY, pad.RightX, pad.RightY);
            _driftNote.Text = $"Reading... {4 - (int)elapsed.TotalSeconds}";
            return;
        }
        _measuring = false;
        Log.Info("controller", $"Drift left {_drift.LeftOffset:P0}, right {_drift.RightOffset:P0}");
        ShowDrift();
        Host.Say(_drift.Left == Verdict.Clean && _drift.Right == Verdict.Clean ? "Sticks stand still. Clean, da." : "Stick moves alone. I saw it.");
    }

    private void ShowDrift()
    {
        _driftLeft.Content = Ui.Tag(_drift.Left);
        _driftRight.Content = Ui.Tag(_drift.Right);
        _driftNote.Text = _drift.Samples == 0 ? "" : $"Off center: left {_drift.LeftOffset:P0}, right {_drift.RightOffset:P0}.";
        Results.Controller = MousePage.Combine(_drift.Left, _drift.Right);
    }

    private void Rumble(double left, double right)
    {
        if (_slot < 0) return;
        XInput.Rumble(_slot, left, right);
        _rumbleStop = DateTime.UtcNow.AddSeconds(1);
    }
}
