namespace InputInspector.Core;

/// <summary>
/// What Detective Ohms says. He speaks in the first person, drops "the" and "a", and likes "Is ..." and "da".
/// The speech bubble shows the text in capital letters.
/// </summary>
public static class OhmsQuotes
{
    public static IReadOnlyList<string> Catchphrases { get; } = new[]
    {
        "In mother country, mouse clicks YOU.",
        "Is left button, da. Always is.",
    };

    public static IReadOnlyList<string> Idle { get; } = new[]
    {
        "In mother country, mouse clicks YOU.",
        "Is left button, da. Always is.",
        "Every click leaves fingerprint. I find it.",
        "Keyboard does not lie. Keyboard only repeats.",
        "I have seen many mice. Some were guilty.",
        "Double click when you click once? Is suspicious.",
        "Rain on window. Crumbs in keyboard. Is noir.",
        "Stick drift is slow crime. I am patient.",
        "Trust nobody. Test everything.",
        "My lens sees all. Also dust.",
        "Is quiet night. Too quiet. Press key.",
        "Webcam is shy? We ask nicely.",
        "I do not change your settings. I only ask questions.",
        "Good detective needs proof. Click button, give proof.",
        "Polling rate is heartbeat of mouse. I listen.",
        "In my city, every key has alibi.",
        "Controller blinks at me. Is nervous, da?",
        "I check. You decide. Is fair deal.",
        "Hat is warm. Case is cold. Let us begin.",
        "No case is too small. Even Scroll Lock.",
        "My mustache is real. Is metal, but real.",
        "Coffee? No. I run on twelve volts and suspicion.",
    };

    private static readonly Dictionary<string, string> TabLines = new()
    {
        ["Overview"] = "Case file is open. Pick suspect.",
        ["Mouse"] = "Click everything. Then move in circles. I watch.",
        ["Keyboard"] = "Press every key. One by one. Is interrogation.",
        ["Controller"] = "Press buttons, move sticks. Controller will talk.",
        ["Webcam"] = "Camera hides? Is case of missing picture.",
    };

    /// <summary>The line Ohms says when a tab opens.</summary>
    public static string ForTab(string tab) => TabLines.TryGetValue(tab, out var line) ? line : Catchphrases[0];

    public static IReadOnlyCollection<string> TabNames => TabLines.Keys;

    /// <summary>A random idle saying that is not the same as the last one.</summary>
    public static string NextIdle(Random random, string? last)
    {
        string next;
        do next = Idle[random.Next(Idle.Count)];
        while (next == last && Idle.Count > 1);
        return next;
    }

    /// <summary>Holiday sayings: the approved line first, then extra lines in the same voice.</summary>
    public static IReadOnlyList<string> ForHoliday(Holiday holiday) => holiday switch
    {
        Holiday.Halloween => new[]
        {
            "Is costume, da. Is not real bolts.",
            "Ghost in machine? I arrest ghost.",
            "Scariest thing tonight? Sticky space bar.",
        },
        Holiday.Christmas => new[]
        {
            "Ded Moroz is here. Gifts for good mouse only.",
            "I checked list two times. Your keyboard is nice.",
            "Snow outside, crumbs inside keyboard. Is tradition.",
        },
        Holiday.NewYear => new[]
        {
            "New year, same suspects.",
            "Resolution: fewer double clicks.",
            "At midnight, every key is innocent again.",
        },
        Holiday.Valentine => new[]
        {
            "My heart is clue. Very big clue.",
            "Roses are red. Mouse is wireless.",
            "I love good alibi. And you, da.",
        },
        Holiday.StPatrick => new[]
        {
            "Four leaves? Is suspicious, da.",
            "Luck is not evidence. Test is evidence.",
            "Green hat. Same detective.",
        },
        Holiday.Easter => new[]
        {
            "Eggs are evidence now.",
            "Somebody hid eggs. I will find all.",
            "Bunny has alibi. Is very fast alibi.",
        },
        Holiday.July4 => new[]
        {
            "Fireworks: loud, bright, guilty.",
            "Many bangs. All accounted for.",
            "I salute flag. Then I test mouse.",
        },
        Holiday.Thanksgiving => new[]
        {
            "Who took last drumstick? I will find.",
            "I am thankful for honest keyboards.",
            "Gravy on keyboard is crime. Is also delicious.",
        },
        _ => Array.Empty<string>(),
    };
}
