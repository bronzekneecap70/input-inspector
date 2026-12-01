using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using InputInspector.Core.Checks;

namespace InputInspector.App.Views;

/// <summary>What a page may ask of the main window.</summary>
public interface IPageHost
{
    HwndSource? Source { get; }
    void Say(string text);
    void Open(string pageName);
}

/// <summary>
/// One tab. Every page starts with its title, ONE short line and an (i) mark with the details (family rule:
/// no info-dump). Pages start their timers and input hooks only while they are shown.
/// </summary>
public abstract class CheckPage
{
    protected CheckPage(IPageHost host) => Host = host;

    protected IPageHost Host { get; }

    /// <summary>The tab name (title case).</summary>
    public abstract string Name { get; }

    public abstract string Glyph { get; }

    /// <summary>The one short line under the title.</summary>
    protected abstract string Line { get; }

    /// <summary>The details behind the (i) mark next to the line.</summary>
    protected abstract string Details { get; }

    private FrameworkElement? _view;

    public FrameworkElement View => _view ??= Wrap(Build());

    protected abstract FrameworkElement Build();

    public virtual void OnShown() { }

    public virtual void OnHidden() { }

    private FrameworkElement Wrap(FrameworkElement body)
    {
        var title = Ui.Text(Name, 30);
        title.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        var line = Ui.WithInfo(Ui.Muted(Line, 15), Details);
        line.Margin = new Thickness(0, 4, 0, 22);
        return Ui.Stack(title, line, body);
    }
}

/// <summary>The results of this session, for the Overview cards. Nothing is saved.</summary>
public static class Results
{
    public static Verdict Mouse { get; set; }
    public static Verdict Keyboard { get; set; }
    public static Verdict Controller { get; set; }
    public static Verdict Webcam { get; set; }
}
