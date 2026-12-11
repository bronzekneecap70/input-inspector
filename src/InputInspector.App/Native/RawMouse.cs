using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace InputInspector.App.Native;

/// <summary>
/// One raw mouse report: which mouse sent it (a touchpad and a second mouse are other devices), movement in sensor
/// counts, and the left button going down or up.
/// </summary>
public readonly record struct RawReport(TimeSpan Time, nint Device, int Dx, int Dy, bool LeftDown, bool LeftUp);

/// <summary>
/// Raw mouse reports (WM_INPUT), one per report the mouse sends: the polling rate counts them, the Aim Check reads
/// their movement counts and the left button.
/// Registered while the Mouse page is open; reports arrive only while the program window has focus.
/// </summary>
public sealed class RawMouse : IDisposable
{
    private readonly HwndSource _source;
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    /// <summary>A movement report arrived (time since start).</summary>
    public event Action<TimeSpan>? Moved;

    /// <summary>Every relative report: movement in sensor counts, and whether the left button went down or up.</summary>
    public event Action<RawReport>? Report;

    public RawMouse(HwndSource source)
    {
        _source = source;
        var device = new RawInputDevice { UsagePage = 0x01, Usage = 0x02, Flags = 0, Target = source.Handle };
        if (!RegisterRawInputDevices(new[] { device }, 1, (uint)Marshal.SizeOf<RawInputDevice>()))
            throw new InvalidOperationException("Raw mouse input is not available.");
        _source.AddHook(Hook);
    }

    private IntPtr Hook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != WmInput) return IntPtr.Zero;
        uint size = (uint)Marshal.SizeOf<RawInputMouse>();
        var data = new RawInputMouse();
        if (GetRawInputData(lParam, RidInput, ref data, ref size, (uint)Marshal.SizeOf<RawInputHeader>()) == uint.MaxValue
            || data.Header.Type != RimTypeMouse || (data.Flags & MouseMoveAbsolute) != 0) return IntPtr.Zero; // tablets and remote desktop send absolute positions
        var time = _clock.Elapsed;
        if (data.LastX != 0 || data.LastY != 0) Moved?.Invoke(time);
        var buttons = data.Buttons & 0xFFFF;
        Report?.Invoke(new RawReport(time, data.Header.Device, data.LastX, data.LastY, (buttons & LeftDown) != 0, (buttons & LeftUp) != 0));
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        _source.RemoveHook(Hook);
        var device = new RawInputDevice { UsagePage = 0x01, Usage = 0x02, Flags = RidevRemove, Target = IntPtr.Zero };
        RegisterRawInputDevices(new[] { device }, 1, (uint)Marshal.SizeOf<RawInputDevice>());
    }

    private const int WmInput = 0x00FF;
    private const uint RidInput = 0x10000003;
    private const uint RimTypeMouse = 0;
    private const uint RidevRemove = 0x00000001;
    private const ushort MouseMoveAbsolute = 0x0001;
    private const uint LeftDown = 0x0001, LeftUp = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputDevice
    {
        public ushort UsagePage;
        public ushort Usage;
        public uint Flags;
        public IntPtr Target;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputHeader
    {
        public uint Type;
        public uint Size;
        public IntPtr Device;
        public IntPtr WParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputMouse
    {
        public RawInputHeader Header;
        public ushort Flags;
        public uint Buttons;
        public uint RawButtons;
        public int LastX;
        public int LastY;
        public uint ExtraInformation;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterRawInputDevices(RawInputDevice[] devices, uint count, uint size);

    [DllImport("user32.dll")]
    private static extern uint GetRawInputData(IntPtr rawInput, uint command, ref RawInputMouse data, ref uint size, uint headerSize);
}
