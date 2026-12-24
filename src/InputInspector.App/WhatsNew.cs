using InputInspector.App.Services;
using InputInspector.Core;

namespace InputInspector.App;

/// <summary>
/// The "What's New" window (family rule 24): after each update, one time, a short list of what changed.
/// Not at the very first start on a PC (then everything is new), and not in the layout test run.
/// </summary>
public static class WhatsNew
{
    /// <summary>The notes for each version, newest first. One short line per change, in plain words.</summary>
    private static readonly (string Version, string[] Lines)[] Notes =
    {
        ("1.1.3", new[]
        {
            "Now built on .NET 10, Microsoft's current long-term version, so it gets Windows security fixes again (support for .NET 8 ended in November 2026).",
        }),
        ("1.1.2", new[]
        {
            "Real DPI: clear steps show where to put the mouse and where to stop. Start on the new strip: press, slide, let go.",
            "Real DPI: more exact. Only the mouse you slide counts (not a touchpad), and a crooked slide is asked again.",
            "Real DPI: up to 5 runs are kept and averaged, and you see when they do not match.",
        }),
        ("1.1.1", new[]
        {
            "Picture Test: the frame rate now counts from the first picture. A camera that needs a moment to start is no longer marked SUSPECT.",
            "Picture Test: the camera now always turns off when you leave the Webcam page, also when it is still starting.",
            "Webcam: a camera that is not plugged in now is no longer shown as GUILTY.",
            "Webcam: each camera shows its result one time, not two times.",
            "Click Test: a button that you let go outside the click pad now counts as let go, so its next clicks count.",
            "Line Test: the program no longer slows down with fast mice (high polling rate).",
            "This \"What's New\" window after each update.",
        }),
        ("1.1.0", new[]
        {
            "Mouse > Aim Check: real DPI, shaky tracking (Still Test) and angle snapping (Line Test).",
            "Webcam > Picture Test: the live picture with the real frame rate and picture size.",
        }),
    };

    public static string Title => $"What's New in Input Inspector {AppData.Version}";

    /// <summary>The text for this version only (also used by the layout pictures).</summary>
    public static string Text() => Text(Notes.Where(n => n.Version == AppData.Version).SelectMany(n => n.Lines));

    private static string Text(IEnumerable<string> lines) =>
        string.Join("\n", lines.Select(l => "• " + l)) + "\n\nThe full list is on the Input Inspector GitHub page (Releases).";

    /// <summary>Shows the window when this is the first start of a new version, and remembers that it was shown.</summary>
    public static void ShowIfNew(System.Windows.Window owner)
    {
        var settings = AppData.Settings;
        var current = AppData.Version;
        if (settings.LastSeenVersion == current || Screenshots.Running) return;
        var firstStart = AppData.FirstStart && !ProgramUpdate.JustUpdated;
        var before = settings.LastSeenVersion; // null: the user came from 1.1.0 or older (or this is the first start)
        settings.LastSeenVersion = current;
        AppData.Save();
        if (firstStart) return;
        var lines = Notes.Where(n => !Updates.IsNewer(n.Version, current) && (before is null ? n.Version == current : Updates.IsNewer(n.Version, before)))
                         .SelectMany(n => n.Lines).ToList();
        if (lines.Count == 0) return;
        MessageDialog.Show(owner, Title, Text(lines));
    }
}
