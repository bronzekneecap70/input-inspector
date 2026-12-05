using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using InputInspector.App.Native;
using InputInspector.App.Services;
using InputInspector.Core.Checks;
using System.Windows.Controls.Primitives;

namespace InputInspector.App.Views;

/// <summary>Cameras that Windows knows, whether they work, and whether Windows lets programs use them. Read only.</summary>
public sealed class WebcamPage(IPageHost host) : CheckPage(host)
{
    public override string Name => "Webcam";
    public override string Glyph => Ui.CameraGlyph;
    protected override string Line => "Find your camera, see its picture and check that Windows lets programs use it.";
    protected override string Details =>
        "Input Inspector reads the camera list and the Windows camera privacy settings, and changes no settings. " +
        "The camera turns on only when you click Start Picture Test, and turns off with Stop or when you leave this page. " +
        "The picture stays on your screen: nothing is saved or sent.\n\n" +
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
        return Ui.Stack(grid, BuildPicture());
    }

    // ---------- Picture Test ----------

    private readonly WrapPanel _sources = new() { Margin = new Thickness(0, 0, 0, 8) };
    private readonly Image _image = new() { Stretch = System.Windows.Media.Stretch.Uniform };
    private readonly TextBlock _screenText = Ui.Muted("The camera is off.", 14);
    private readonly TextBlock _resolution = Ui.Text("–", 14);
    private readonly TextBlock _fps = Ui.Text("–", 14);
    private readonly ContentControl _pictureTag = new() { Content = Ui.Tag(Verdict.NotTested) };
    private readonly TextBlock _pictureNote = Ui.Muted("");
    private readonly Button _startStop = new() { Content = "Start Picture Test", Margin = new Thickness(0, 0, 10, 10), HorizontalAlignment = HorizontalAlignment.Left };
    private IReadOnlyList<CameraSource> _sourceList = Array.Empty<CameraSource>();
    private string? _sourceId;
    private CameraPreview? _preview;
    private System.Windows.Media.Imaging.WriteableBitmap? _bitmap;
    private System.Windows.Threading.DispatcherTimer? _pictureTimer;
    private readonly System.Diagnostics.Stopwatch _running = new();
    private int _frames, _framesInSecond, _drawPending;
    private long _firstFrameTicks; // when the first picture arrived (0: none yet); the frame rate counts from there
    private bool _visible;
    private double _brightness = 255, _darkest = 255;
    private byte[] _latest = Array.Empty<byte>();
    private int _latestW, _latestH;
    private Verdict _pictureVerdict;
    private Verdict _accessVerdict;
    private bool _judged;
    private Border? _pictureCard;
    private readonly object _frameLock = new();

    private FrameworkElement BuildPicture()
    {
        _startStop.SetResourceReference(FrameworkElement.StyleProperty, "PrimaryButton");
        _startStop.IsEnabled = false; // until the camera list is read
        _startStop.Click += async (_, _) => await ToggleAsync();
        var screen = new Grid { Height = 300 };
        screen.Children.Add(_screenText);
        _screenText.HorizontalAlignment = HorizontalAlignment.Center;
        _screenText.VerticalAlignment = VerticalAlignment.Center;
        screen.Children.Add(_image);
        var frame = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Child = screen };
        // A 16:9 screen, up to 560 px wide, on the left; it shrinks with a narrow window.
        var holder = new Grid { Margin = new Thickness(0, 0, 0, 12) };
        holder.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MaxWidth = 560 });
        holder.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        holder.Children.Add(frame);
        frame.SizeChanged += (_, e) => { if (e.WidthChanged) screen.Height = Math.Round(e.NewSize.Width * 9 / 16); };
        frame.SetResourceReference(Border.BackgroundProperty, "InputBrush");
        frame.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        var facts = Ui.Stack(
            Ui.Fact("Picture size", _resolution, "The size of each picture, in pixels. 1920 × 1080 is Full HD, 1280 × 720 is HD."),
            Ui.Fact("Frame rate", _fps, "Pictures per second: what the camera really sends, next to what it promises. " +
                                         "Many cameras slow down in low light to make a brighter picture."),
            Ui.Fact("Result", _pictureTag),
            _pictureNote.WithMargin(0, 0, 0, 10));
        var card = Ui.Card(Ui.Stack(Ui.CardTitle("Picture Test", "Shows the live picture and measures the real frame rate for 5 seconds. " +
                                                                  "The picture is not saved or sent."),
            _sources, holder, facts, Ui.Buttons(_startStop)));
        card.Margin = new Thickness(0, 0, 0, 16);
        _pictureCard = card;
        return card;
    }

    private async Task LoadSourcesAsync()
    {
        try { _sourceList = await CameraPreview.ListAsync(); }
        catch (Exception ex)
        {
            Log.Warn("webcam", "Picture sources not readable: " + ex.Message);
            _sourceList = Array.Empty<CameraSource>();
        }
        _sources.Children.Clear();
        if (_sourceId is null || _sourceList.All(c => c.Id != _sourceId)) _sourceId = _sourceList.FirstOrDefault()?.Id;
        if (_sourceList.Count > 1)
            foreach (var cam in _sourceList)
            {
                var option = new RadioButton { Content = cam.Name, GroupName = "camsource", IsChecked = cam.Id == _sourceId,
                    Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(12, 6, 12, 6) };
                option.SetResourceReference(FrameworkElement.StyleProperty, "TabButton");
                option.Checked += async (_, _) => { _sourceId = cam.Id; if (_preview is not null) { await StopAsync(); await StartAsync(); } };
                _sources.Children.Add(option);
            }
        _startStop.IsEnabled = _sourceList.Count > 0;
        // No camera: the Cameras card already says so, so the Picture Test stays hidden (no repeated text).
        // The layout screenshots still show it.
        if (_pictureCard is not null)
            _pictureCard.Visibility = _sourceList.Count > 0 || Screenshots.Folder is not null ? Visibility.Visible : Visibility.Collapsed;
        if (_preview is null) _screenText.Text = _sourceList.Count > 0 ? "The camera is off. Click Start Picture Test." : "No camera to test.";
    }

    private async Task ToggleAsync()
    {
        _startStop.IsEnabled = false;
        try
        {
            if (_preview is null) await StartAsync(); else await StopAsync();
        }
        finally { _startStop.IsEnabled = _sourceList.Count > 0; }
    }

    private async Task StartAsync()
    {
        if (_sourceId is null) return;
        _screenText.Text = "Starting the camera...";
        _pictureNote.Text = "";
        var preview = new CameraPreview();
        try
        {
            await preview.StartAsync(_sourceId);
        }
        catch (Exception ex) when (!_visible)
        {
            Log.Info("webcam", "Picture Test start ended after the page closed: " + ex.GetType().Name);
            await preview.DisposeAsync();
            _screenText.Text = "The camera is off.";
            return;
        }
        catch (Exception ex)
        {
            await preview.DisposeAsync();
            Log.Warn("webcam", "Picture Test did not start: " + ex.GetType().Name);
            _screenText.Text = "The camera is off.";
            _pictureNote.Text = ex is CameraException ? ex.Message : "The camera did not start. Close other programs that use the camera and try again.";
            _pictureVerdict = Verdict.Guilty;
            _pictureTag.Content = Ui.Tag(Verdict.Guilty);
            Publish();
            return;
        }
        if (!_visible)
        {
            // The page closed while the camera was starting: turn it off at once (the camera is on only on this page).
            await preview.DisposeAsync();
            _screenText.Text = "The camera is off.";
            return;
        }
        _preview = preview;
        _firstFrameTicks = 0;
        _frames = _framesInSecond = 0;
        _judged = false;
        _darkest = 255;
        _running.Restart();
        _resolution.Text = $"{preview.Width} × {preview.Height}";
        _fps.Text = "measuring...";
        _pictureTag.Content = Ui.Tag(Verdict.NotTested);
        _screenText.Text = "Waiting for the first picture...";
        preview.Frame += OnFrame;
        _startStop.Content = "Stop";
        _pictureTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _pictureTimer.Tick += (_, _) => PictureTick();
        _pictureTimer.Start();
        Log.Info("webcam", $"Picture Test on: {preview.Width}x{preview.Height}, promised {preview.PromisedFps:0.#} fps");
        Host.Say("Smile. Is not mugshot. Probably.");
    }

    private async Task StopAsync()
    {
        _pictureTimer?.Stop();
        _pictureTimer = null;
        if (_preview is { } preview)
        {
            _preview = null;
            preview.Frame -= OnFrame;
            await preview.DisposeAsync();
            Log.Info("webcam", "Picture Test off");
        }
        _image.Source = null;
        _bitmap = null;
        _screenText.Text = "The camera is off.";
        _startStop.Content = "Start Picture Test";
    }

    /// <summary>Runs on the camera's thread: counts the picture and keeps the newest one for the screen.</summary>
    private void OnFrame(int w, int h, byte[] bgra)
    {
        // The first picture only starts the clock: a camera needs a moment to start, and that time is not its frame rate.
        if (Interlocked.CompareExchange(ref _firstFrameTicks, Math.Max(1, _running.ElapsedTicks), 0) != 0) Interlocked.Increment(ref _frames);
        Interlocked.Increment(ref _framesInSecond);
        var b = PictureCheck.Brightness(bgra);
        _brightness = b;
        if (Interlocked.Exchange(ref _drawPending, 1) == 1) return; // the screen is still busy with the last one
        lock (_frameLock)
        {
            if (_latest.Length != bgra.Length) _latest = new byte[bgra.Length];
            Buffer.BlockCopy(bgra, 0, _latest, 0, bgra.Length);
            _latestW = w;
            _latestH = h;
        }
        _image.Dispatcher.BeginInvoke(new Action(Draw));
    }

    private void Draw()
    {
        try
        {
            if (_preview is null) return;
            lock (_frameLock)
            {
                if (_bitmap is null || _bitmap.PixelWidth != _latestW || _bitmap.PixelHeight != _latestH)
                {
                    _bitmap = new System.Windows.Media.Imaging.WriteableBitmap(_latestW, _latestH, 96, 96, System.Windows.Media.PixelFormats.Bgr32, null);
                    _image.Source = _bitmap;
                }
                _bitmap.WritePixels(new Int32Rect(0, 0, _latestW, _latestH), _latest, _latestW * 4, 0);
            }
            _screenText.Text = "";
        }
        finally { Interlocked.Exchange(ref _drawPending, 0); }
    }

    private void PictureTick()
    {
        if (_preview is not { } preview) return;
        var lastSecond = Interlocked.Exchange(ref _framesInSecond, 0);
        _darkest = Math.Min(_darkest, _brightness);
        var promised = preview.PromisedFps > 0 ? $" (camera promises {preview.PromisedFps:0.#})" : "";
        _fps.Text = $"{lastSecond} per second{promised}";
        if (_judged) return;
        // Measure for 5 seconds from the first picture. No picture after 10 seconds: the camera sends nothing.
        var first = Interlocked.Read(ref _firstFrameTicks);
        var since = first == 0 ? TimeSpan.Zero : TimeSpan.FromSeconds((_running.ElapsedTicks - first) / (double)Stopwatch.Frequency);
        if (first == 0 ? _running.Elapsed < TimeSpan.FromSeconds(10) : since < TimeSpan.FromSeconds(5)) return;
        _judged = true;

        var measured = PictureCheck.Fps(Volatile.Read(ref _frames), since);
        _pictureVerdict = PictureCheck.Judge(measured, preview.PromisedFps, _brightness);
        _pictureTag.Content = Ui.Tag(_pictureVerdict);
        _pictureNote.Text = _pictureVerdict switch
        {
            Verdict.Clean => $"The camera sends {measured:0.#} pictures per second, as promised.",
            Verdict.Guilty => "No picture arrived. Close other programs that use the camera, check the cable, then try again.",
            _ when _brightness < PictureCheck.BlackLevel => "The picture is black. Is a lens cover or privacy shutter closed?",
            _ => $"Only {measured:0.#} pictures per second. Turn on a light (cameras slow down in the dark) and test again.",
        };
        Log.Info("webcam", $"Picture Test {measured:0.#} fps of {preview.PromisedFps:0.#}, brightness {_brightness:0}");
        Host.Say(_pictureVerdict == Verdict.Clean ? "Picture is sharp. Camera has nothing to hide." : "Camera is hiding something. Look closer.");
        Publish();
    }

    private void Publish() => Results.Webcam = MousePage.Combine(_accessVerdict, _pictureVerdict);

    public override void OnHidden()
    {
        _visible = false;
        _ = StopAsync();
    }

    public override void OnShown()
    {
        _visible = true;
        _ = RefreshAsync();
        _ = LoadSourcesAsync();
    }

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
        // One camera already shows its own tag; the card tag only adds news for a privacy block or several cameras.
        _verdict.Visibility = cameras.Count > 1 || verdict == Verdict.Suspect ? Visibility.Visible : Visibility.Collapsed;
        _accessVerdict = verdict;
        Publish();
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
