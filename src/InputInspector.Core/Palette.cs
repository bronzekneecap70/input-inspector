namespace InputInspector.Core;

/// <summary>
/// "Pure noir": greys and silver only. Amber is kept for Detective Ohms' eye and lens, so no screen color uses it.
/// Light = "Case file", dark = "Rainy night". Both themes have the same keys (a test checks it).
/// </summary>
public static class Palette
{
    /// <summary>The four bands of the top stripe (the same in both themes).</summary>
    public static IReadOnlyList<string> Stripe { get; } = new[] { "#1A1B1F", "#4E5868", "#9A9DA5", "#D9DDE3" };

    public static IReadOnlyDictionary<string, string> Dark { get; } = new Dictionary<string, string>
    {
        ["BgBrush"] = "#111214", ["SidebarBrush"] = "#16171A", ["CardBrush"] = "#1D1F23", ["InputBrush"] = "#26282D",
        ["HoverBrush"] = "#2E3137", ["LineBrush"] = "#34373E", ["TextBrush"] = "#E8E8E8", ["MutedBrush"] = "#9A9DA5",
        ["AccentBrush"] = "#D9DDE3", ["AccentHoverBrush"] = "#F0F2F5", ["OnAccentBrush"] = "#111214", ["SteelBrush"] = "#7D8899",
        ["OkBrush"] = "#9BD3A0", ["WarnBrush"] = "#B8C4D6", ["BadBrush"] = "#F07A7A",
        ["OkTagBrush"] = "#1F2B22", ["WarnTagBrush"] = "#252A33", ["BadTagBrush"] = "#33201F",
        ["LitBrush"] = "#D9DDE3", ["OnLitBrush"] = "#111214", ["DoneBrush"] = "#3A4250",
        ["BubbleBrush"] = "#E8E8E8", ["InkBrush"] = "#111214",
    };

    public static IReadOnlyDictionary<string, string> Light { get; } = new Dictionary<string, string>
    {
        ["BgBrush"] = "#EBEBEC", ["SidebarBrush"] = "#E1E2E4", ["CardBrush"] = "#FFFFFF", ["InputBrush"] = "#F2F2F3",
        ["HoverBrush"] = "#E4E5E8", ["LineBrush"] = "#C6C7CB", ["TextBrush"] = "#1A1B1F", ["MutedBrush"] = "#595C64",
        ["AccentBrush"] = "#2A2C31", ["AccentHoverBrush"] = "#40434A", ["OnAccentBrush"] = "#FFFFFF", ["SteelBrush"] = "#4E5868",
        ["OkBrush"] = "#2E7D45", ["WarnBrush"] = "#4E5868", ["BadBrush"] = "#B23A3A",
        ["OkTagBrush"] = "#E2F0E5", ["WarnTagBrush"] = "#E3E6EB", ["BadTagBrush"] = "#F5E1E1",
        ["LitBrush"] = "#2A2C31", ["OnLitBrush"] = "#FFFFFF", ["DoneBrush"] = "#C9CED8",
        ["BubbleBrush"] = "#FFFFFF", ["InkBrush"] = "#1A1B1F",
    };

    /// <summary>The title bar color (Windows COLORREF, 0x00BBGGRR) for the page background of a theme.</summary>
    public static int TitleBarColor(bool light) => ToColorRef((light ? Light : Dark)["BgBrush"]);

    public static int TitleTextColor(bool light) => ToColorRef((light ? Light : Dark)["TextBrush"]);

    public static int ToColorRef(string hex)
    {
        var rgb = Convert.ToInt32(hex.TrimStart('#'), 16);
        return ((rgb & 0xFF) << 16) | (rgb & 0xFF00) | ((rgb >> 16) & 0xFF);
    }
}
