namespace InputInspector.Core.Checks;

/// <summary>The result of one check. The program shows it as a word, a color and an icon.</summary>
public enum Verdict
{
    /// <summary>Not tested yet.</summary>
    NotTested,
    /// <summary>Works as expected.</summary>
    Clean,
    /// <summary>Something looks wrong now and then. Test again to be sure.</summary>
    Suspect,
    /// <summary>The problem happens often: the part is most likely faulty.</summary>
    Guilty,
}

public static class VerdictText
{
    public static string Word(Verdict verdict) => verdict switch
    {
        Verdict.Clean => "CLEAN",
        Verdict.Suspect => "SUSPECT",
        Verdict.Guilty => "GUILTY",
        _ => "NOT TESTED",
    };

    /// <summary>The hover text for the tag.</summary>
    public static string Explain(Verdict verdict) => verdict switch
    {
        Verdict.Clean => "Clean: no problem was found in this test.",
        Verdict.Suspect => "Suspect: a problem showed up once or twice. Test again; if it comes back, the part may be wearing out.",
        Verdict.Guilty => "Guilty: the problem happened again and again. The part is most likely faulty.",
        _ => "Not tested: do the test on this page to get a result.",
    };

    /// <summary>The worse of two verdicts (a part is as good as its worst test).</summary>
    public static Verdict Worst(Verdict a, Verdict b) => (Verdict)Math.Max((int)a, (int)b);
}
