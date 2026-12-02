using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.MediaProperties;

namespace InputInspector.App.Native;

/// <summary>A message for the user when the camera does not start.</summary>
public sealed class CameraException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>A camera that can show a picture.</summary>
public sealed record CameraSource(string Id, string Name);

/// <summary>
/// The Picture Test: a live picture from one camera, with its real frame rate. Pictures stay in memory only: nothing
/// is saved or sent. The camera is on only between Start and Stop (and stops when the page closes).
/// </summary>
public sealed class CameraPreview : IAsyncDisposable
{
    private MediaCapture? _capture;
    private MediaFrameReader? _reader;
    private byte[] _buffer = Array.Empty<byte>();
    private readonly object _lock = new();

    /// <summary>A new picture: width, height and BGRA pixels (the array is reused, copy what you keep).</summary>
    public event Action<int, int, byte[]>? Frame;

    public int Width { get; private set; }
    public int Height { get; private set; }

    /// <summary>The frame rate the camera promises for the chosen format.</summary>
    public double PromisedFps { get; private set; }

    /// <summary>Cameras that give a color picture.</summary>
    public static async Task<IReadOnlyList<CameraSource>> ListAsync()
    {
        var groups = await MediaFrameSourceGroup.FindAllAsync();
        return groups.Where(g => g.SourceInfos.Any(s => s.SourceKind == MediaFrameSourceKind.Color))
                     .Select(g => new CameraSource(g.Id, g.DisplayName)).ToList();
    }

    public async Task StartAsync(string id)
    {
        var group = await MediaFrameSourceGroup.FromIdAsync(id) ?? throw new CameraException("The camera is gone. Check the cable and click Check Again.");
        var info = group.SourceInfos.Where(s => s.SourceKind == MediaFrameSourceKind.Color)
                        .OrderBy(s => s.MediaStreamType == MediaStreamType.VideoPreview ? 0 : s.MediaStreamType == MediaStreamType.VideoRecord ? 1 : 2)
                        .First();
        _capture = new MediaCapture();
        var exclusive = true;
        try
        {
            await _capture.InitializeAsync(Settings(group, MediaCaptureSharingMode.ExclusiveControl));
        }
        catch (Exception ex) when (ex is not UnauthorizedAccessException)
        {
            // Another program has the camera: watch along (the format cannot be changed then).
            _capture.Dispose();
            _capture = new MediaCapture();
            exclusive = false;
            try { await _capture.InitializeAsync(Settings(group, MediaCaptureSharingMode.SharedReadOnly)); }
            catch (Exception inner) { throw Explain(inner); }
        }
        catch (UnauthorizedAccessException ex) { throw Explain(ex); }

        var source = _capture.FrameSources[info.Id];
        if (exclusive && Best(source.SupportedFormats) is { } best)
        {
            try { await source.SetFormatAsync(best); }
            catch (Exception ex) { Services.Log.Warn("webcam", "Format not set: " + ex.Message); }
        }
        var format = source.CurrentFormat;
        Width = (int)format.VideoFormat.Width;
        Height = (int)format.VideoFormat.Height;
        PromisedFps = format.FrameRate.Denominator == 0 ? 0 : (double)format.FrameRate.Numerator / format.FrameRate.Denominator;

        _reader = await _capture.CreateFrameReaderAsync(source, MediaEncodingSubtypes.Bgra8);
        _reader.AcquisitionMode = MediaFrameReaderAcquisitionMode.Realtime;
        _reader.FrameArrived += OnFrame;
        var status = await _reader.StartAsync();
        if (status != MediaFrameReaderStartStatus.Success)
            throw new CameraException(status == MediaFrameReaderStartStatus.ExclusiveControlNotAvailable
                ? "Another program uses the camera. Close it and try again."
                : "The camera did not start. Close other programs that use the camera and try again.");
    }

    private static MediaCaptureInitializationSettings Settings(MediaFrameSourceGroup group, MediaCaptureSharingMode mode) => new()
    {
        SourceGroup = group,
        SharingMode = mode,
        StreamingCaptureMode = StreamingCaptureMode.Video,
        MemoryPreference = MediaCaptureMemoryPreference.Cpu,
    };

    /// <summary>The sharpest format that still gives about 30 pictures per second (else the sharpest one).</summary>
    private static MediaFrameFormat? Best(IEnumerable<MediaFrameFormat> formats)
    {
        static double Fps(MediaFrameFormat f) => f.FrameRate.Denominator == 0 ? 0 : (double)f.FrameRate.Numerator / f.FrameRate.Denominator;
        return formats.Where(f => f.VideoFormat is { Width: > 0, Height: > 0 })
                      .OrderByDescending(f => Fps(f) >= 29)
                      .ThenByDescending(f => (long)f.VideoFormat.Width * f.VideoFormat.Height)
                      .ThenByDescending(Fps)
                      .FirstOrDefault();
    }

    private static CameraException Explain(Exception ex) => ex is UnauthorizedAccessException
        ? new CameraException("Windows does not let desktop programs use the camera. Turn it on in Camera Privacy Settings.", ex)
        : new CameraException("The camera did not start. Close other programs that use the camera and try again.", ex);

    private void OnFrame(MediaFrameReader sender, MediaFrameArrivedEventArgs args)
    {
        using var frame = sender.TryAcquireLatestFrame();
        var bitmap = frame?.VideoMediaFrame?.SoftwareBitmap;
        if (bitmap is null) return;
        SoftwareBitmap? converted = null;
        try
        {
            if (bitmap.BitmapPixelFormat != BitmapPixelFormat.Bgra8)
                bitmap = converted = SoftwareBitmap.Convert(bitmap, BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore);
            int w = bitmap.PixelWidth, h = bitmap.PixelHeight;
            lock (_lock)
            {
                if (_buffer.Length != w * h * 4) _buffer = new byte[w * h * 4];
                bitmap.CopyToBuffer(_buffer.AsBuffer());
                Frame?.Invoke(w, h, _buffer);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or COMException)
        {
            Services.Log.Warn("webcam", "Frame skipped: " + ex.Message);
        }
        finally { converted?.Dispose(); }
    }

    public async ValueTask DisposeAsync()
    {
        if (_reader is { } reader)
        {
            reader.FrameArrived -= OnFrame;
            try { await reader.StopAsync(); } catch (Exception ex) { Services.Log.Warn("webcam", "Stop: " + ex.Message); }
            reader.Dispose();
            _reader = null;
        }
        _capture?.Dispose();
        _capture = null;
    }
}
