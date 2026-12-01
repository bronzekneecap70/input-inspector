using System.Runtime.InteropServices;

namespace InputInspector.App.Native;

/// <summary>One reading of an Xbox-type controller. Sticks are -1..1, triggers 0..1.</summary>
public readonly record struct PadState(
    bool Connected, ushort Buttons, double LeftX, double LeftY, double RightX, double RightY, double LeftTrigger, double RightTrigger)
{
    public bool IsDown(ushort button) => (Buttons & button) != 0;
}

/// <summary>
/// XInput: the Windows way to read Xbox and most PC controllers. Read only, plus a short rumble test the user starts.
/// </summary>
public static class XInput
{
    public const ushort DpadUp = 0x0001, DpadDown = 0x0002, DpadLeft = 0x0004, DpadRight = 0x0008, Start = 0x0010, Back = 0x0020,
        LeftThumb = 0x0040, RightThumb = 0x0080, LeftShoulder = 0x0100, RightShoulder = 0x0200, A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000;

    public static readonly (ushort Bit, string Name)[] ButtonNames =
    {
        (A, "A"), (B, "B"), (X, "X"), (Y, "Y"), (LeftShoulder, "LB"), (RightShoulder, "RB"), (Back, "View"), (Start, "Menu"),
        (LeftThumb, "LS"), (RightThumb, "RS"), (DpadUp, "Up"), (DpadDown, "Down"), (DpadLeft, "Left"), (DpadRight, "Right"),
    };

    private static bool _missing;

    public static PadState Read(int slot)
    {
        if (_missing) return default;
        try
        {
            if (XInputGetState((uint)slot, out var state) != 0) return default;
            var p = state.Gamepad;
            return new PadState(true, p.Buttons, Stick(p.ThumbLX), Stick(p.ThumbLY), Stick(p.ThumbRX), Stick(p.ThumbRY),
                p.LeftTrigger / 255.0, p.RightTrigger / 255.0);
        }
        catch (DllNotFoundException)
        {
            _missing = true; // very old Windows without XInput 1.4
            return default;
        }
    }

    /// <summary>Rumble: 0..1 for the left (strong) and right (light) motor. 0, 0 stops it.</summary>
    public static void Rumble(int slot, double left, double right)
    {
        if (_missing) return;
        var v = new Vibration { Left = (ushort)(Math.Clamp(left, 0, 1) * 65535), Right = (ushort)(Math.Clamp(right, 0, 1) * 65535) };
        try { XInputSetState((uint)slot, ref v); }
        catch (DllNotFoundException) { _missing = true; }
    }

    private static double Stick(short value) => Math.Max(-1.0, value / 32767.0);

    [StructLayout(LayoutKind.Sequential)]
    private struct Gamepad
    {
        public ushort Buttons;
        public byte LeftTrigger;
        public byte RightTrigger;
        public short ThumbLX;
        public short ThumbLY;
        public short ThumbRX;
        public short ThumbRY;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct State
    {
        public uint PacketNumber;
        public Gamepad Gamepad;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Vibration
    {
        public ushort Left;
        public ushort Right;
    }

    [DllImport("xinput1_4.dll")]
    private static extern uint XInputGetState(uint userIndex, out State state);

    [DllImport("xinput1_4.dll")]
    private static extern uint XInputSetState(uint userIndex, ref Vibration vibration);
}
