using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using InputInspector.App.Native;
using InputInspector.App.Services;
using InputInspector.Core.Checks;

namespace InputInspector.App.Views;

/// <summary>The case file: one card per device type with its result, and a button to start that test.</summary>
public sealed class OverviewPage(IPageHost host) : CheckPage(host)
{
    public override string Name => "Overview";
    public override string Glyph => "";
    protected override string Line => "Pick a device to test.";
    protected override string Details =>
        "Input Inspector reads and tests only. It changes no settings, installs nothing and sends nothing.\n\n" +
        "Each test shows a result: CLEAN (no problem found), SUSPECT (a problem showed up once or twice) or GUILTY " +
        "(the problem happens again and again).";

    private readonly UniformGrid _grid = new() { Columns = 2 };
    private readonly Dictionary<string, (TextBlock Found, ContentControl Tag)> _cards = new();

    protected override FrameworkElement Build()
    {
        _grid.Children.Add(Card("Mouse", Ui.MouseGlyph, "Clicks, scroll wheel and polling rate."));
        _grid.Children.Add(Card("Keyboard", Ui.KeyboardGlyph, "Every key, double presses and how many keys work at once."));
        _grid.Children.Add(Card("Controller", Ui.ControllerGlyph, "Buttons, sticks, triggers, stick drift and rumble."));
        _grid.Children.Add(Card("Webcam", Ui.CameraGlyph, "Camera found, working, and allowed by Windows."));
        _grid.SizeChanged += (_, e) => _grid.Columns = e.NewSize.Width < 640 ? 1 : e.NewSize.Width < 1150 ? 2 : 4;
        return _grid;
    }

    private Border Card(string page, string glyph, string what)
    {
        var found = Ui.Muted("", 13);
        var tag = new ContentControl();
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var icon = Ui.Icon(glyph, 26, "SteelBrush").WithMargin(0, 0, 12, 0);
        DockPanel.SetDock(icon, Dock.Left);
        head.Children.Add(icon);
        head.Children.Add(Ui.Text(page, 20));
        var body = Ui.Stack(head, Ui.Text(what, 14).WithMargin(0, 0, 0, 8), found.WithMargin(0, 0, 0, 12), tag.WithMargin(0, 0, 0, 14),
            Ui.Buttons(Ui.Button("Start Test", () => Host.Open(page), primary: true)));
        _cards[page] = (found, tag);
        var card = Ui.Card(body);
        card.Margin = new Thickness(0, 0, 16, 16);
        return card;
    }

    public override void OnShown()
    {
        Set("Mouse", "Uses the mouse you hold now.", Results.Mouse);
        Set("Keyboard", "Uses the keyboard you type on now.", Results.Keyboard);
        var pads = Enumerable.Range(0, 4).Count(i => XInput.Read(i).Connected);
        Set("Controller", pads switch { 0 => "No controller connected now.", 1 => "1 controller connected.", _ => $"{pads} controllers connected." },
            Results.Controller);
        Set("Webcam", "Looking for cameras...", Results.Webcam);
        _ = FindCamerasAsync();
    }

    private async Task FindCamerasAsync()
    {
        var cameras = await Task.Run(Cameras.List);
        var text = cameras.Count switch { 0 => "No camera found.", 1 => "1 camera found.", _ => $"{cameras.Count} cameras found." };
        Set("Webcam", text, Results.Webcam);
    }

    private void Set(string page, string found, Verdict verdict)
    {
        var (f, tag) = _cards[page];
        f.Text = found;
        tag.Content = Ui.Tag(verdict);
    }
}
