using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using InputInspector.App.Native;
using InputInspector.App.Services;
using InputInspector.Core.Checks;

namespace InputInspector.App.Views;

/// <summary>Cameras that Windows knows, whether they work, and whether Windows lets programs use them. Read only.</summary>
public sealed class WebcamPage(IPageHost host) : CheckPage(host)
{
    public override string Name => "Webcam";
    public override string Glyph => Ui.CameraGlyph;
    protected override string Line => "Find your camera and check that Windows lets programs use it.";
    protected override string Details =>
        "Input Inspector reads the camera list and the Windows camera privacy settings. It does not turn the camera on " +
        "and changes no settings. To see the picture, use \"Open Camera App\".\n\n" +
        "A camera can be blocked in three places: for the whole PC, for apps from the Microsoft Store, and for desktop programs " +
        "(most video call and streaming programs are desktop programs).";

    private readonly StackPanel _cameras = new();
    private readonly StackPanel _access = new();
    private readonly ContentControl _verdict = new();

    protected override FrameworkElement Build()
    {
        var found = Ui.Card(Ui.Stack(Ui.CardTitle("Cameras"), _cameras, _verdict.WithMargin(0, 4, 0, 14),
            Ui.Buttons(Ui.Button("Open Camera App", OpenCamera, primary: true), Ui.Button("Check Again", () => _ = RefreshAsync()))));
        var access = Ui.Card(Ui.Stack(Ui.CardTitle("Windows Privacy", "These switches are in Windows Settings > Privacy & security > Camera. " +
                                                                          "Input Inspector only reads them."),
            _access, Ui.Buttons(Ui.Button("Open Camera Privacy Settings", OpenPrivacy))));
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(found);
        grid.Children.Add(access);
        grid.SizeChanged += (_, e) => MousePage.Flow(grid, found, access, e.NewSize.Width >= 900);
        MousePage.Flow(grid, found, access, true);
        return grid;
    }

    public override void OnShown() => _ = RefreshAsync();

    private async Task RefreshAsync()
    {
        _cameras.Children.Clear();
        _cameras.Children.Add(Ui.Muted("Looking for cameras..."));
        var (cameras, access) = await Task.Run(() => (Cameras.List(), Cameras.Access()));
        Log.Info("webcam", $"{cameras.Count} found, {cameras.Count(c => c.Problem is not null)} with a problem, " +
                           $"device {(access.DeviceAllowed ? "on" : "off")}, apps {(access.AppsAllowed ? "on" : "off")}, " +
                           $"desktop {(access.DesktopAppsAllowed ? "on" : "off")}");

        _cameras.Children.Clear();
        if (cameras.Count == 0)
            _cameras.Children.Add(Ui.WithInfo(Ui.Text("No camera found.", 15),
                "Check the cable or the camera's own on/off switch or cover. Built-in laptop cameras can have a key (often F8 or F10) that turns them off."));
        foreach (var camera in cameras)
        {
            var row = Ui.Fact(camera.Name, Ui.Tag(camera.Problem is null ? Verdict.Clean : Verdict.Guilty), camera.Problem);
            _cameras.Children.Add(row);
        }

        _access.Children.Clear();
        _access.Children.Add(Ui.Fact("Camera on this PC", Switch(access.DeviceAllowed)));
        _access.Children.Add(Ui.Fact("Apps may use it", Switch(access.AppsAllowed)));
        _access.Children.Add(Ui.Fact("Desktop programs may use it", Switch(access.DesktopAppsAllowed)));
        if (access.InUseBy.Count > 0)
            _access.Children.Add(Ui.Fact("In use now by", Ui.Text(string.Join(", ", access.InUseBy), 14),
                "Most cameras work with one program at a time. Close this program before you use the camera somewhere else."));

        // No camera at all is not a fault (many PCs have none): it stays "not tested".
        var verdict = cameras.Count == 0 ? Verdict.NotTested
            : cameras.Any(c => c.Problem is not null) ? Verdict.Guilty
            : !access.DeviceAllowed || !access.AppsAllowed || !access.DesktopAppsAllowed ? Verdict.Suspect
            : Verdict.Clean;
        _verdict.Content = Ui.Tag(verdict);
        Results.Webcam = verdict;
        if (verdict == Verdict.Suspect) Host.Say("Camera is fine. Windows keeps it locked. Is privacy switch.");
    }

    private static FrameworkElement Switch(bool on) => Ui.Text(on ? "On" : "Off (blocked)", 14, on ? "OkBrush" : "BadBrush");

    private static void OpenCamera() => Open("microsoft.windows.camera:");

    private static void OpenPrivacy() => Open("ms-settings:privacy-webcam");

    private static void Open(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Log.Warn("webcam", $"Could not open {uri}: {ex.Message}");
        }
    }
}
