using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace InputInspector.App.Native;

/// <summary>
/// Raw mouse reports (WM_INPUT), one per report the mouse sends. Used only to count reports for the polling rate.
/// Registered while the Mouse page is open; reports arrive only while the program window has focus.
/// </summary>
public sealed class RawMouse : IDisposable
{
    private readonly HwndSource _source;
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    /// <summary>A movement report arrived (time since start).</summary>
    public event Action<TimeSpan>? Moved;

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
        if (GetRawInputData(lParam, RidInput, ref data, ref size, (uint)Marshal.SizeOf<RawInputHeader>()) != uint.MaxValue
            && data.Header.Type == RimTypeMouse && (data.LastX != 0 || data.LastY != 0))
            Moved?.Invoke(_clock.Elapsed);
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
