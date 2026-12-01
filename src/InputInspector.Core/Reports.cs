namespace InputInspector.Core;

/// <summary>
/// "Report a Bug" and "Request a Feature". They go through the family relay (a small Cloudflare Worker) into the
/// owner's private inbox "input-inspector-inbox". Only the text the user sees in the window is sent.
/// Relay route: POST /app/input-inspector/report or /idea, header "X-Pixel-Posse: input-inspector".
/// </summary>
public static class Reports
{
    public const string RelayName = "input-inspector";
    public const string AppName = "Input Inspector";
    public const int MaxTitle = 80;
    public const int MaxText = 5000;

    /// <summary>A message for the user when the text is too short for the relay, or null when it is OK.</summary>
    public static string? Problem(string title, string text)
    {
        if (title.Trim().Length < 3) return "Please write a short title (3 letters or more).";
        if (text.Trim().Length < 10) return "Please write a bit more (10 letters or more).";
        return null;
    }

    public static string Clean(string s, int max)
    {
        var t = new string(s.Where(c => c == '\n' || c == '\t' || !char.IsControl(c)).ToArray()).Trim();
        return t.Length > max ? t[..max] : t;
    }

    /// <summary>The text that is sent for a bug report, with the end of the log when the user ticked the box.</summary>
    public static string BugText(string text, string? log)
    {
        var body = text.Trim();
        if (!string.IsNullOrWhiteSpace(log))
        {
            var room = Math.Max(0, MaxText - body.Length - 20);
            var tail = log.Length > room ? log[^room..] : log;
            body += "\n\n--- log ---\n" + tail;
        }
        return Clean(body, MaxText);
    }

    /// <summary>The relay path and JSON body. Kind is "report" or "idea".</summary>
    public static (string Path, object Body) Message(string kind, string title, string text, string version) =>
        ($"/app/{RelayName}/{kind}", new { title = Clean(title, MaxTitle), text = Clean(text, MaxText), version = Clean(version, 20) });
}
