using System.Reflection;
using System.Text.RegularExpressions;
using InputInspector.Core;
using InputInspector.Core.Checks;

var tests = typeof(Tests).GetMethods(BindingFlags.Public | BindingFlags.Static);
var failed = 0;
foreach (var t in tests)
{
    try { t.Invoke(null, null); Console.WriteLine($"PASS {t.Name}"); }
    catch (TargetInvocationException e) { failed++; Console.WriteLine($"FAIL {t.Name}: {e.InnerException?.Message}"); }
}
Console.WriteLine($"{tests.Length - failed}/{tests.Length} passed");
return failed == 0 ? 0 : 1;

static class Tests
{
    static void Check(bool ok, string what) { if (!ok) throw new Exception(what); }

    static TimeSpan Ms(double ms) => TimeSpan.FromMilliseconds(ms);

    // ---------- Detective Ohms ----------

    public static void OhmsSpeaksInTheFirstPerson()
    {
        var all = OhmsQuotes.Idle.Concat(OhmsQuotes.TabNames.Select(OhmsQuotes.ForTab))
            .Concat(Enum.GetValues<Holiday>().SelectMany(OhmsQuotes.ForHoliday));
        foreach (var s in all)
            Check(!Regex.IsMatch(s, @"\b(Ohms|Detective|he|him|his)\b", RegexOptions.IgnoreCase), $"\"{s}\" must be first person");
    }

    public static void OhmsHasBothCatchphrasesAndTwentySayings()
    {
        foreach (var c in OhmsQuotes.Catchphrases) Check(OhmsQuotes.Idle.Contains(c), $"idle list has \"{c}\"");
        Check(OhmsQuotes.Idle.Count >= 20, "at least 20 idle sayings");
        Check(OhmsQuotes.Idle.Distinct().Count() == OhmsQuotes.Idle.Count, "no saying twice");
    }

    public static void EveryHolidayHasTheApprovedLineFirst()
    {
        var approved = new Dictionary<Holiday, string>
        {
            [Holiday.Halloween] = "Is costume, da. Is not real bolts.",
            [Holiday.Christmas] = "Ded Moroz is here. Gifts for good mouse only.",
            [Holiday.NewYear] = "New year, same suspects.",
            [Holiday.Valentine] = "My heart is clue. Very big clue.",
            [Holiday.StPatrick] = "Four leaves? Is suspicious, da.",
            [Holiday.Easter] = "Eggs are evidence now.",
            [Holiday.July4] = "Fireworks: loud, bright, guilty.",
            [Holiday.Thanksgiving] = "Who took last drumstick? I will find.",
        };
        foreach (var (h, line) in approved)
        {
            var lines = OhmsQuotes.ForHoliday(h);
            Check(lines.Count >= 3 && lines[0] == line, $"{h} starts with the approved line and has 3 lines");
        }
    }

    public static void NextIdleNeverRepeats()
    {
        var r = new Random(7);
        string? last = null;
        for (var i = 0; i < 500; i++)
        {
            var next = OhmsQuotes.NextIdle(r, last);
            Check(next != last, "same saying two times in a row");
            last = next;
        }
    }

    // ---------- Tabs (family rule: title case) ----------

    public static void TabNamesUseTitleCase()
    {
        var small = new HashSet<string> { "a", "an", "the", "and", "or", "of", "to", "in", "on", "for", "at", "by" };
        foreach (var tab in OhmsQuotes.TabNames)
        {
            var words = tab.Split(' ');
            for (var i = 0; i < words.Length; i++)
                Check(i > 0 && small.Contains(words[i]) || char.IsUpper(words[i][0]), $"tab \"{tab}\" uses title case");
        }
    }

    // ---------- Holidays ----------

    public static void HolidayWindowIsSevenDaysBeforeToOneDayAfter()
    {
        Check(Holidays.Active(new DateOnly(2026, 10, 24)) == Holiday.Halloween, "7 days before Halloween");
        Check(Holidays.Active(new DateOnly(2026, 10, 23)) == Holiday.None, "8 days before Halloween");
        Check(Holidays.Active(new DateOnly(2026, 11, 1)) == Holiday.Halloween, "1 day after Halloween");
        Check(Holidays.Active(new DateOnly(2026, 11, 2)) == Holiday.None, "2 days after Halloween");
    }

    public static void ChristmasAndNewYearNearerWins()
    {
        Check(Holidays.Active(new DateOnly(2026, 12, 26)) == Holiday.Christmas, "Dec 26 is Christmas");
        Check(Holidays.Active(new DateOnly(2026, 12, 27)) == Holiday.NewYear, "Dec 27 is New Year");
        Check(Holidays.Active(new DateOnly(2027, 1, 2)) == Holiday.NewYear, "Jan 2 is New Year");
    }

    public static void EasterAndThanksgivingDates()
    {
        Check(Holidays.EasterSunday(2026) == new DateOnly(2026, 4, 5), "Easter 2026");
        Check(Holidays.EasterSunday(2027) == new DateOnly(2027, 3, 28), "Easter 2027");
        Check(Holidays.FourthThursdayOfNovember(2026) == new DateOnly(2026, 11, 26), "Thanksgiving 2026");
    }

    public static void HolidayArgumentParses()
    {
        Check(Holidays.Parse("newyear") == Holiday.NewYear, "newyear");
        Check(Holidays.Parse("July4") == Holiday.July4, "july4");
        Check(Holidays.Parse("birthday") is null, "unknown");
    }

    // ---------- Chatter (double click / double key) ----------

    public static void NormalClicksAreClean()
    {
        var d = new ChatterDetector(ChatterDetector.MouseGap);
        for (var i = 0; i < 10; i++)
        {
            d.Press("Left", Ms(i * 300));
            d.Release("Left", Ms(i * 300 + 90));
        }
        Check(d.Presses("Left") == 10 && d.VerdictFor("Left") == Verdict.Clean, "10 clean clicks");
    }

    public static void FastSecondPressIsChatter()
    {
        var d = new ChatterDetector(ChatterDetector.MouseGap);
        d.Press("Left", Ms(0)); d.Release("Left", Ms(80));
        Check(d.Press("Left", Ms(95)), "press 15 ms after release is chatter");
        d.Release("Left", Ms(110));
        Check(d.VerdictFor("Left") == Verdict.Suspect, "one bad press = suspect");
        for (var i = 1; i <= 2; i++) { d.Press("Left", Ms(110 + i * 20)); d.Release("Left", Ms(115 + i * 20)); }
        Check(d.VerdictFor("Left") == Verdict.Guilty, "three bad presses = guilty");
        Check(d.Suspects.SequenceEqual(new[] { "Left" }), "Left is the suspect");
    }

    public static void HeldKeyRepeatIsNotAPress()
    {
        var d = new ChatterDetector(ChatterDetector.KeyGap);
        d.Press("1E", Ms(0));
        for (var i = 1; i < 20; i++) Check(!d.Press("1E", Ms(i * 33)), "repeat is not chatter");
        d.Release("1E", Ms(700));
        Check(d.Presses("1E") == 1, "a held key is one press");
    }

    public static void NoPressesIsNotTested() =>
        Check(new ChatterDetector(ChatterDetector.KeyGap).Overall == Verdict.NotTested, "empty = not tested");

    // ---------- Polling rate ----------

    static PollingRate Feed(double hz, double seconds, double jitterMs = 0, int seed = 1)
    {
        var p = new PollingRate();
        var r = new Random(seed);
        var step = 1000.0 / hz;
        for (double t = 0; t < seconds * 1000; t += step) p.Report(Ms(t + (r.NextDouble() - 0.5) * jitterMs));
        return p;
    }

    public static void PollingRateFindsStandardRates()
    {
        foreach (var hz in new[] { 125, 500, 1000, 4000 })
        {
            var p = Feed(hz, 3, jitterMs: Math.Min(0.3, 300.0 / hz / 2));
            Check(p.HasResult, $"{hz} Hz has a result after 3 s");
            Check(p.Nearest == hz, $"{hz} Hz measured as {p.Measured:0} -> {p.Nearest}");
            Check(p.Verdict == Verdict.Clean, $"{hz} Hz is clean");
        }
    }

    public static void PollingRateNeedsSteadyMovement()
    {
        var p = new PollingRate();
        for (var burst = 0; burst < 20; burst++)                 // short twitches with long pauses
            for (var i = 0; i < 5; i++) p.Report(Ms(burst * 500 + i * 1));
        Check(!p.HasResult, "twitches alone give no result");
    }

    public static void UnsteadyRateIsSuspect()
    {
        var p = Feed(700, 3);
        Check(p.HasResult && p.Verdict == Verdict.Suspect, $"700 Hz is between rates ({p.Measured:0})");
    }

    // ---------- Stick drift ----------

    public static void CenteredSticksAreClean()
    {
        var d = new StickDrift();
        for (var i = 0; i < 60; i++) d.Add(0.01, -0.01, 0.0, 0.02);
        Check(d.Left == Verdict.Clean && d.Right == Verdict.Clean, "clean sticks");
    }

    public static void DriftingStickIsFound()
    {
        var d = new StickDrift();
        for (var i = 0; i < 60; i++) d.Add(0.08, 0.0, 0.0, -0.2);
        d.Add(0, 0, 0, 0);
        Check(d.Left == Verdict.Suspect, "8 % = suspect");
        Check(d.Right == Verdict.Guilty, "20 % = guilty");
    }

    // ---------- Keyboard map ----------

    public static void KeyboardHas104UniqueKeys()
    {
        var keys = KeyboardLayout.Keys;
        Check(keys.Count == 104, $"104 keys, found {keys.Count}");
        Check(keys.Select(k => k.Id).Distinct().Count() == keys.Count, "unique ids");
    }

    public static void KeysDoNotOverlapAndFitTheBoard()
    {
        var keys = KeyboardLayout.Keys;
        foreach (var k in keys)
            Check(k.X >= 0 && k.Y >= 0 && k.X + k.W <= KeyboardLayout.Width + 1e-9 && k.Y + k.H <= KeyboardLayout.Height + 1e-9, $"{k.Label} fits");
        for (var i = 0; i < keys.Count; i++)
            for (var j = i + 1; j < keys.Count; j++)
            {
                var a = keys[i]; var b = keys[j];
                var overlap = a.X < b.X + b.W - 1e-9 && b.X < a.X + a.W - 1e-9 && a.Y < b.Y + b.H - 1e-9 && b.Y < a.Y + a.H - 1e-9;
                Check(!overlap, $"{a.Id} {a.Label} overlaps {b.Id} {b.Label}");
            }
    }

    public static void EveryKeyboardSizeFitsWithUniqueKeys()
    {
        var expected = new Dictionary<KeyboardSize, int>
        {
            [KeyboardSize.Full] = 104, [KeyboardSize.Tkl] = 87, [KeyboardSize.Percent75] = 82,
            [KeyboardSize.Percent65] = 67, [KeyboardSize.Percent60] = 61,
        };
        Check(KeyboardLayout.Maps.Count == 5, "5 sizes");
        foreach (var map in KeyboardLayout.Maps)
        {
            var keys = map.Keys;
            Check(keys.Count == expected[map.Size], $"{map.Name}: {expected[map.Size]} keys, found {keys.Count}");
            Check(keys.Select(k => k.Id).Distinct().Count() == keys.Count, $"{map.Name}: unique ids");
            foreach (var k in keys)
            {
                Check(k.X >= 0 && k.Y >= 0 && k.X + k.W <= map.Width + 1e-9 && k.Y + k.H <= map.Height + 1e-9, $"{map.Name}: {k.Label} fits");
                Check(KeyboardLayout.Find(k.Id) is not null, $"{map.Name}: {k.Id} is a real key");
            }
            for (var i = 0; i < keys.Count; i++)
                for (var j = i + 1; j < keys.Count; j++)
                {
                    var a = keys[i]; var b = keys[j];
                    Check(!(a.X < b.X + b.W - 1e-9 && b.X < a.X + a.W - 1e-9 && a.Y < b.Y + b.H - 1e-9 && b.Y < a.Y + a.H - 1e-9),
                        $"{map.Name}: {a.Label} overlaps {b.Label}");
                }
        }
        Check(AppSettings.FromJson("{\"KeyboardSize\": \"Percent60\"}").KeyboardSize == KeyboardSize.Percent60, "size is saved");
        Check(AppSettings.FromJson("{}").KeyboardSize == KeyboardSize.Full, "full size by default");
        Check(!AppSettings.FromJson("{}").Online, "Offline by default");
    }

    // ---------- Aim Check and Picture Test ----------

    public static void DpiFromAKnownDistance()
    {
        var r = AimCheck.Dpi(3150, 10.0);                         // 800 DPI mouse moved 10 cm = 3150 counts
        Check(r is { } d && Math.Abs(d.Dpi - 800) < 2 && d.Nearest == 800, "800 DPI over 10 cm");
        Check(AimCheck.Dpi(-6740, 10.7) is { Nearest: 1600 }, "moving left counts too");
        Check(AimCheck.Dpi(50, 10) is null, "too short gives no result");
        Check(AimCheck.Distances.Length == 3, "three distances");
    }

    public static void DpiTrackerUsesTheMouseThatMovedAndChecksTheLine()
    {
        var t = new DpiTracker();
        for (var i = 0; i < 1575; i++) t.Add(1, 4, i % 50 == 0 ? 1 : 0); // 1600 DPI mouse, 10 cm, a little wobble
        for (var i = 0; i < 30; i++) t.Add(2, 1, 1);                       // touchpad noise from another device
        var run = t.Finish(10.0);
        Check(run.Problem == DpiProblem.None && run.Nearest == 1600 && Math.Abs(run.Dpi - 1600) < 5, $"1600 DPI run, got {run.Dpi:0} {run.Problem}");

        var zigzag = new DpiTracker();
        for (var i = 0; i < 200; i++) zigzag.Add(1, 10, i / 10 % 2 == 0 ? 8 : -8); // 2000 counts right, big up-down swings
        Check(zigzag.Finish(10.0).Problem == DpiProblem.NotStraight, "zigzag move is not straight");

        var back = new DpiTracker();
        for (var i = 0; i < 100; i++) back.Add(1, 20, 0);
        for (var i = 0; i < 95; i++) back.Add(1, -20, 0);                 // slid there and most of the way back
        Check(back.Finish(10.0).Problem != DpiProblem.None, "there and back is not a run");

        Check(new DpiTracker().Finish(10.0).Problem == DpiProblem.TooShort, "no move is too short");
    }

    public static void DpiAverageShowsTheSpread()
    {
        var a = AimCheck.Average(new[] { 1590.0, 1600, 1610 });
        Check(a is { Nearest: 1600 } x && Math.Abs(x.Average - 1600) < 0.1 && x.SpreadPercent < AimCheck.SteadySpread, "steady runs");
        Check(AimCheck.Average(new[] { 1400.0, 1600 }) is { SpreadPercent: > AimCheck.SteadySpread }, "runs far apart");
        Check(AimCheck.Average(Array.Empty<double>()) is null, "no runs, no average");
    }

    public static void StillMouseSendsNothing()
    {
        Check(AimCheck.StillTest(0, 0) == Verdict.Clean, "no reports = clean");
        Check(AimCheck.StillTest(2, 3) == Verdict.Suspect, "a twitch = suspect");
        Check(AimCheck.StillTest(40, 90) == Verdict.Guilty, "drifting = guilty");
    }

    public static void AngleSnappingFindsTooStraightLines()
    {
        var rng = new Random(7);
        var hand = Enumerable.Range(0, 300).Select(_ => (3, rng.Next(-1, 2))).ToList();     // wobbly hand line
        var snapped = Enumerable.Range(0, 300).Select(_ => (3, 0)).ToList();                // perfectly level
        Check(AimCheck.Snapping(hand) is { Verdict: Verdict.Clean }, "hand line is clean");
        Check(AimCheck.Snapping(snapped) is { Verdict: Verdict.Suspect }, "level line is suspect");
        Check(AimCheck.Snapping(snapped.Take(50)) is null, "short line gives no result");
        Check(AimCheck.Snapping(Enumerable.Range(0, 300).Select(_ => (1, 5))) is null, "up-down line gives no result");
    }

    public static void PictureVerdicts()
    {
        Check(PictureCheck.Judge(29.7, 30, 120) == Verdict.Clean, "30 fps camera at 29.7 is clean");
        Check(PictureCheck.Judge(15, 30, 120) == Verdict.Suspect, "half the frame rate is suspect");
        Check(PictureCheck.Judge(30, 30, 2) == Verdict.Suspect, "black picture is suspect");
        Check(PictureCheck.Judge(0, 30, 0) == Verdict.Guilty, "no picture is guilty");
        Check(Math.Abs(PictureCheck.Fps(150, TimeSpan.FromSeconds(5)) - 30) < 1e-9, "fps");
        var white = Enumerable.Repeat((byte)255, 4 * 64 * 64).ToArray();
        Check(PictureCheck.Brightness(white) > 250, "white is bright");
        Check(PictureCheck.Brightness(new byte[4 * 64 * 64]) < 1, "black is dark");
    }

    public static void KeyIdsFromWindowsMessages()
    {
        Check(KeyboardLayout.IdFor(0x0D, 0x1C, false) == "1C", "Enter");
        Check(KeyboardLayout.IdFor(0x0D, 0x1C, true) == "E01C", "numpad Enter");
        Check(KeyboardLayout.IdFor(0x10, 0x36, false) == "36", "right Shift");
        Check(KeyboardLayout.IdFor(0x13, 0x45, false) == "E045", "Pause");
        Check(KeyboardLayout.IdFor(0x90, 0x45, true) == "45", "Num Lock");
        Check(KeyboardLayout.Find(KeyboardLayout.IdFor(0x24, 0x47, false))?.Label == "7", "Home with Num Lock off is numpad 7");
        Check(KeyboardLayout.Find(KeyboardLayout.IdFor(0x24, 0x47, true))?.Label == "Home", "Home key");
    }

    // ---------- Palette, settings, reports ----------

    public static void LightAndDarkHaveTheSameKeys() =>
        Check(Palette.Light.Keys.OrderBy(k => k).SequenceEqual(Palette.Dark.Keys.OrderBy(k => k)), "same keys");

    public static void NoAmberInTheScreenColors()
    {
        foreach (var hex in Palette.Light.Values.Concat(Palette.Dark.Values).Concat(Palette.Stripe))
        {
            var rgb = Convert.ToInt32(hex.TrimStart('#')[^6..], 16);
            int r = (rgb >> 16) & 255, g = (rgb >> 8) & 255, b = rgb & 255;
            Check(!(r > 180 && g > 100 && b < 80 && r - b > 120), $"{hex} looks amber (amber is only for Ohms' eye and lens)");
        }
    }

    public static void TitleBarColorIsThePageColor()
    {
        Check(Palette.TitleBarColor(false) == 0x00141211, "dark #111214 -> 0x00141211");
        Check(Palette.TitleBarColor(true) == 0x00ECEBEB, "light #EBEBEC -> 0x00ECEBEB");
    }

    public static void BrokenSettingsGiveDefaults()
    {
        var s = AppSettings.FromJson("{ not json");
        Check(s.Theme == ThemeChoice.Windows && s.HolidayCostumes, "defaults");
        var round = AppSettings.FromJson(new AppSettings { Theme = ThemeChoice.Light, HolidayCostumes = false }.ToJson());
        Check(round.Theme == ThemeChoice.Light && !round.HolidayCostumes, "round trip");
    }

    public static void WhatsNewVersionIsSaved()
    {
        Check(AppSettings.FromJson("{\"Online\": true}").LastSeenVersion is null, "settings from 1.1.0 have no seen version");
        var round = AppSettings.FromJson(new AppSettings { LastSeenVersion = "1.1.1" }.ToJson());
        Check(round.LastSeenVersion == "1.1.1", "seen version round trip");
        Check(Updates.IsNewer("1.1.1", "1.1.0") && !Updates.IsNewer("1.1.0", "1.1.1"), "1.1.1 is after 1.1.0");
    }

    public static void BugTextKeepsTheEndOfALongLog()
    {
        var log = string.Join("\n", Enumerable.Range(0, 2000).Select(i => $"line {i}"));
        var text = Reports.BugText("The page froze.", log);
        Check(text.Length <= Reports.MaxText, "fits the relay limit");
        Check(text.Contains("line 1999") && !text.Contains("line 0\n"), "keeps the newest log lines");
        Check(text.StartsWith("The page froze."), "the user's text first");
    }

    public static void ReportGoesToTheProgramsOwnInbox()
    {
        var (path, _) = Reports.Message("report", "Title", "Some text here", "0.1.0");
        Check(path == "/app/input-inspector/report", path);
    }

    // ---------- Updates ----------

    public static void VersionsCompare()
    {
        Check(Updates.IsNewer("v1.0.0", "0.9.3"), "1.0.0 > 0.9.3");
        Check(Updates.IsNewer("1.0.1", "1.0.0"), "1.0.1 > 1.0.0");
        Check(!Updates.IsNewer("1.0.0", "1.0.0"), "same is not newer");
        Check(!Updates.IsNewer("0.9", "1.0.0"), "older");
        Check(!Updates.IsNewer("garbage", "1.0.0"), "garbage");
        Check(Updates.IsNewer("1.1.0-beta", "1.0.0"), "suffix ignored");
    }

    public static void ReleaseJsonIsRead()
    {
        var json = """
        {"tag_name":"v1.0.0","html_url":"https://example.test/r","assets":[
          {"name":"InputInspector.exe","size":123,"browser_download_url":"https://example.test/InputInspector.exe",
           "digest":"sha256:ABCDEF0123456789abcdef0123456789abcdef0123456789abcdef0123456789"},
          {"name":"InputInspector.exe.sha256","browser_download_url":"https://example.test/x.sha256"}]}
        """;
        var r = Updates.FromGitHubJson(json);
        Check(r.Version == "1.0.0" && r.Size == 123 && r.DownloadUrl.EndsWith("InputInspector.exe"), "fields");
        Check(r.Sha256 == "abcdef0123456789abcdef0123456789abcdef0123456789abcdef0123456789", "digest lower case");
        Check(r.ShaFileUrl == "https://example.test/x.sha256", "sha file");
        var threw = false;
        try { Updates.FromGitHubJson("""{"tag_name":"v1","assets":[]}"""); } catch (InvalidDataException) { threw = true; }
        Check(threw, "no exe = damaged");
    }

    public static void ShaFileIsRead()
    {
        var hash = new string('a', 64);
        Check(Updates.ShaFromText(hash + "  InputInspector.exe\n") == hash, "hash + name");
        Check(Updates.ShaFromText("nope") is null, "garbage");
    }
}
