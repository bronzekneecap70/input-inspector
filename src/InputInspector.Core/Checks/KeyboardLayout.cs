namespace InputInspector.Core.Checks;

/// <summary>One key on the on-screen keyboard. Position and size are in key units (1 = a letter key).</summary>
public sealed record KeyCap(string Id, string Label, double X, double Y, double W = 1, double H = 1);

/// <summary>The keyboard sizes people use most. The user picks one on the Keyboard page.</summary>
public enum KeyboardSize { Full, Tkl, Percent75, Percent65, Percent60 }

/// <summary>One keyboard picture: its keys and its size in key units.</summary>
public sealed record KeyboardMap(KeyboardSize Size, string Name, string Explain, IReadOnlyList<KeyCap> Keys, double Width, double Height);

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

    // ---------- Smaller keyboards ----------

    /// <summary>Number pad keys: a tenkeyless (TKL) keyboard is the full keyboard without them.</summary>
    private static readonly HashSet<string> NumPad = new() { "45", "E035", "37", "4A", "47", "48", "49", "4E", "4B", "4C", "4D", "4F", "50", "51", "E01C", "52", "53" };

    public static IReadOnlyList<KeyboardMap> Maps { get; } = new[]
    {
        new KeyboardMap(KeyboardSize.Full, "Full Size", "Full size: 104 keys, with the number pad on the right.", Keys, Width, Height),
        new KeyboardMap(KeyboardSize.Tkl, "TKL", "Tenkeyless (TKL): 87 keys. A full keyboard without the number pad.",
            Keys.Where(k => !NumPad.Contains(k.Id)).ToList(), 18.25, Height),
        Compact(KeyboardSize.Percent75, "75%", "75%: F keys on top, arrows and a few editing keys packed in a column on the right."),
        Compact(KeyboardSize.Percent65, "65%", "65%: no F key row, but arrows and a column of editing keys on the right."),
        Compact(KeyboardSize.Percent60, "60%", "60%: letters, numbers and modifiers only. Arrows and F keys sit behind the Fn key."),
    };

    public static KeyboardMap Map(KeyboardSize size) => Maps.First(m => m.Size == size);

    /// <summary>
    /// The compact sizes. The Fn key and the light keys are left out: the keyboard handles them itself and never tells
    /// Windows, so no program can test them. Their place stays empty.
    /// </summary>
    private static KeyboardMap Compact(KeyboardSize size, string name, string explain)
    {
        var keys = new List<KeyCap>();
        void Row(double y, params (string Id, string Label, double W)[] row)
        {
            var x = 0.0;
            foreach (var (id, label, w) in row)
            {
                if (id.Length > 0) keys.Add(new KeyCap(id, label, x, y, w));
                x += w;
            }
        }
        (string, string, double) K(string id, string label, double w = 1) => (id, label, w);
        (string, string, double) Gap(double w) => ("", "", w);
        var numbers = new[] { K("02", "1"), K("03", "2"), K("04", "3"), K("05", "4"), K("06", "5"), K("07", "6"), K("08", "7"), K("09", "8"), K("0A", "9"), K("0B", "0"), K("0C", "-"), K("0D", "=") };
        var top = new[] { K("10", "Q"), K("11", "W"), K("12", "E"), K("13", "R"), K("14", "T"), K("15", "Y"), K("16", "U"), K("17", "I"), K("18", "O"), K("19", "P"), K("1A", "["), K("1B", "]") };
        var home = new[] { K("1E", "A"), K("1F", "S"), K("20", "D"), K("21", "F"), K("22", "G"), K("23", "H"), K("24", "J"), K("25", "K"), K("26", "L"), K("27", ";"), K("28", "'") };
        var bottom = new[] { K("2C", "Z"), K("2D", "X"), K("2E", "C"), K("2F", "V"), K("30", "B"), K("31", "N"), K("32", "M"), K("33", ","), K("34", "."), K("35", "/") };
        (string, string, double)[] Join(params IEnumerable<(string, string, double)>[] parts) => parts.SelectMany(p => p).ToArray();

        if (size == KeyboardSize.Percent60)
        {
            Row(0, Join(new[] { K("01", "Esc") }, numbers, new[] { K("0E", "Backspace", 2) }));
            Row(1, Join(new[] { K("0F", "Tab", 1.5) }, top, new[] { K("2B", "\\", 1.5) }));
            Row(2, Join(new[] { K("3A", "Caps", 1.75) }, home, new[] { K("1C", "Enter", 2.25) }));
            Row(3, Join(new[] { K("2A", "Shift", 2.25) }, bottom, new[] { K("36", "Shift", 2.75) }));
            Row(4, K("1D", "Ctrl", 1.25), K("E05B", "Win", 1.25), K("38", "Alt", 1.25), K("39", "", 6.25),
                K("E038", "Alt", 1.25), K("E05C", "Win", 1.25), K("E05D", "Menu", 1.25), K("E01D", "Ctrl", 1.25));
            return new KeyboardMap(size, name, explain, keys, 15, 5);
        }

        var y = 0.0;
        if (size == KeyboardSize.Percent75)
        {
            Row(0, K("01", "Esc"), Gap(0.25), K("3B", "F1"), K("3C", "F2"), K("3D", "F3"), K("3E", "F4"), Gap(0.25),
                K("3F", "F5"), K("40", "F6"), K("41", "F7"), K("42", "F8"), Gap(0.25),
                K("43", "F9"), K("44", "F10"), K("57", "F11"), K("58", "F12"), Gap(0.25), K("E037", "PrtSc"), K("E053", "Del"));
            y = 1.25;
            Row(y, Join(new[] { K("29", "`") }, numbers, new[] { K("0E", "Backspace", 2), K("E047", "Home") }));
        }
        else
        {
            // 65%: Esc takes the place of ` (Fn + Esc types it).
            Row(y, Join(new[] { K("01", "Esc") }, numbers, new[] { K("0E", "Backspace", 2), K("E053", "Del") }));
        }
        Row(y + 1, Join(new[] { K("0F", "Tab", 1.5) }, top, new[] { K("2B", "\\", 1.5), K("E049", "PgUp") }));
        Row(y + 2, Join(new[] { K("3A", "Caps", 1.75) }, home, new[] { K("1C", "Enter", 2.25), K("E051", "PgDn") }));
        Row(y + 3, Join(new[] { K("2A", "Shift", 2.25) }, bottom, new[] { K("36", "Shift", 1.75), K("E048", "↑"), K("E04F", "End") }));
        Row(y + 4, K("1D", "Ctrl", 1.25), K("E05B", "Win", 1.25), K("38", "Alt", 1.25), K("39", "", 6.25),
            K("E038", "Alt"), Gap(1), K("E01D", "Ctrl"), K("E04B", "←"), K("E050", "↓"), K("E04D", "→"));
        return new KeyboardMap(size, name, explain, keys, 16, y + 5);
    }
}
