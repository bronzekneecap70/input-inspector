namespace InputInspector.Core.Checks;

/// <summary>One key on the on-screen keyboard. Position and size are in key units (1 = a letter key).</summary>
public sealed record KeyCap(string Id, string Label, double X, double Y, double W = 1, double H = 1);

/// <summary>
/// A full-size US keyboard (104 keys). Keys are found by their scan code (the key's place on the board, not its
/// letter), so the test works with every keyboard language. Id = scan code in hex, "E0" in front for extended keys.
/// </summary>
public static class KeyboardLayout
{
    public const double Width = 22.5;
    public const double Height = 6.5;

    public static IReadOnlyList<KeyCap> Keys { get; } = Build();

    private static List<KeyCap> Build()
    {
        var keys = new List<KeyCap>();
        void Row(double y, double x, params (string Id, string Label, double W)[] row)
        {
            foreach (var (id, label, w) in row)
            {
                if (id.Length > 0) keys.Add(new KeyCap(id, label, x, y, w));
                x += w;
            }
        }
        (string, string, double) K(string id, string label, double w = 1) => (id, label, w);
        (string, string, double) Gap(double w) => ("", "", w);

        Row(0, 0, K("01", "Esc"), Gap(1), K("3B", "F1"), K("3C", "F2"), K("3D", "F3"), K("3E", "F4"), Gap(0.5),
            K("3F", "F5"), K("40", "F6"), K("41", "F7"), K("42", "F8"), Gap(0.5),
            K("43", "F9"), K("44", "F10"), K("57", "F11"), K("58", "F12"), Gap(0.25),
            K("E037", "PrtSc"), K("46", "ScrLk"), K("E045", "Pause"));

        Row(1.5, 0, K("29", "`"), K("02", "1"), K("03", "2"), K("04", "3"), K("05", "4"), K("06", "5"), K("07", "6"),
            K("08", "7"), K("09", "8"), K("0A", "9"), K("0B", "0"), K("0C", "-"), K("0D", "="), K("0E", "Backspace", 2), Gap(0.25),
            K("E052", "Ins"), K("E047", "Home"), K("E049", "PgUp"), Gap(0.25),
            K("45", "Num"), K("E035", "/"), K("37", "*"), K("4A", "-"));

        Row(2.5, 0, K("0F", "Tab", 1.5), K("10", "Q"), K("11", "W"), K("12", "E"), K("13", "R"), K("14", "T"), K("15", "Y"),
            K("16", "U"), K("17", "I"), K("18", "O"), K("19", "P"), K("1A", "["), K("1B", "]"), K("2B", "\\", 1.5), Gap(0.25),
            K("E053", "Del"), K("E04F", "End"), K("E051", "PgDn"), Gap(0.25),
            K("47", "7"), K("48", "8"), K("49", "9"));
        keys.Add(new KeyCap("4E", "+", 21.5, 2.5, 1, 2));

        Row(3.5, 0, K("3A", "Caps", 1.75), K("1E", "A"), K("1F", "S"), K("20", "D"), K("21", "F"), K("22", "G"), K("23", "H"),
            K("24", "J"), K("25", "K"), K("26", "L"), K("27", ";"), K("28", "'"), K("1C", "Enter", 2.25), Gap(3.5),
            K("4B", "4"), K("4C", "5"), K("4D", "6"));

        Row(4.5, 0, K("2A", "Shift", 2.25), K("2C", "Z"), K("2D", "X"), K("2E", "C"), K("2F", "V"), K("30", "B"), K("31", "N"),
            K("32", "M"), K("33", ","), K("34", "."), K("35", "/"), K("36", "Shift", 2.75), Gap(1.25),
            K("E048", "↑"), Gap(1.25), K("4F", "1"), K("50", "2"), K("51", "3"));
        keys.Add(new KeyCap("E01C", "Enter", 21.5, 4.5, 1, 2));

        Row(5.5, 0, K("1D", "Ctrl", 1.25), K("E05B", "Win", 1.25), K("38", "Alt", 1.25), K("39", "", 6.25),
            K("E038", "Alt", 1.25), K("E05C", "Win", 1.25), K("E05D", "Menu", 1.25), K("E01D", "Ctrl", 1.25), Gap(0.25),
            K("E04B", "←"), K("E050", "↓"), K("E04D", "→"), Gap(0.25), K("52", "0", 2), K("53", "."));
        return keys;
    }

    private const int VkPause = 0x13, VkNumLock = 0x90, VkShift = 0x10, VkRShift = 0xA1;

    /// <summary>
    /// The key id for a Windows key message: the virtual key, the scan code (lParam bits 16-23) and the extended flag
    /// (lParam bit 24). Pause and Num Lock share scan code 45, so they are told apart by the virtual key.
    /// </summary>
    public static string IdFor(int virtualKey, int scanCode, bool extended)
    {
        if (virtualKey == VkPause) return "E045";
        if (virtualKey == VkNumLock) return "45";
        if (virtualKey is VkShift or VkRShift && scanCode == 0x36) return "36";
        return extended ? $"E0{scanCode:X2}" : $"{scanCode:X2}";
    }

    public static KeyCap? Find(string id) => Keys.FirstOrDefault(k => k.Id == id);
}
