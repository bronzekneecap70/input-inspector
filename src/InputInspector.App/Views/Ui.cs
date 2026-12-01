using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using InputInspector.Core.Checks;

namespace InputInspector.App.Views;

/// <summary>Small building blocks, so every page has the same look: titles, cards, buttons, tags and (i) marks.</summary>
public static class Ui
{
    public static TextBlock Text(string text, double size = 14, string brush = "TextBrush", bool bold = false)
    {
        var t = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap, LineHeight = size * 1.35 };
        if (bold) t.FontWeight = FontWeights.SemiBold;
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    public static TextBlock Muted(string text, double size = 13) => Text(text, size, "MutedBrush");

    /// <summary>The (i) mark: the details are in its hover text, so the page stays short.</summary>
    public static ContentControl Info(string details)
    {
        var mark = new ContentControl { ToolTip = details };
        mark.SetResourceReference(FrameworkElement.StyleProperty, "InfoMark");
        return mark;
    }

    /// <summary>A text with an (i) mark after it, on one line that wraps.</summary>
    public static WrapPanel WithInfo(FrameworkElement element, string details)
    {
        var row = new WrapPanel();
        row.Children.Add(element);
        row.Children.Add(Info(details));
        return row;
    }

    public static Border Card(UIElement child, double padding = 20)
    {
        var card = new Border
        {
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(padding),
            Margin = new Thickness(0, 0, 0, 16),
            Child = child,
        };
        card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        return card;
    }

    /// <summary>A card title: typewriter text with a short line under it, like a label on a case file.</summary>
    public static StackPanel CardTitle(string title, string? details = null)
    {
        var head = new WrapPanel();
        head.Children.Add(Text(title, 18, bold: false));
        if (details is not null) head.Children.Add(Info(details));
        var rule = new Border { Height = 2, Width = 36, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 6, 0, 14) };
        rule.SetResourceReference(Border.BackgroundProperty, "SteelBrush");
        var box = new StackPanel();
        box.Children.Add(head);
        box.Children.Add(rule);
        return box;
    }

    public static Button Button(string text, Action onClick, bool primary = false)
    {
        var b = new Button { Content = text, Margin = new Thickness(0, 0, 10, 10), HorizontalAlignment = HorizontalAlignment.Left };
        b.SetResourceReference(FrameworkElement.StyleProperty, primary ? "PrimaryButton" : "BaseButton");
        b.Click += (_, _) => onClick();
        return b;
    }

    /// <summary>Buttons always go in a WrapPanel, so they move to the next line in a narrow window.</summary>
    public static WrapPanel Buttons(params UIElement[] buttons)
    {
        var panel = new WrapPanel { Margin = new Thickness(0, 6, 0, -10) };
        foreach (var b in buttons) panel.Children.Add(b);
        return panel;
    }

    public static StackPanel Stack(params UIElement[] children)
    {
        var panel = new StackPanel();
        foreach (var c in children) panel.Children.Add(c);
        return panel;
    }

    public static T WithMargin<T>(this T element, double left, double top, double right, double bottom) where T : FrameworkElement
    {
        element.Margin = new Thickness(left, top, right, bottom);
        return element;
    }

    /// <summary>A Segoe icon (Windows' own icon font) in the given color.</summary>
    public static TextBlock Icon(string glyph, double size, string brush = "TextBrush")
    {
        var t = new TextBlock
        {
            Text = glyph,
            FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
            FontSize = size,
            VerticalAlignment = VerticalAlignment.Center,
        };
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    public const string MouseGlyph = "", KeyboardGlyph = "", ControllerGlyph = "", CameraGlyph = "",
        GearGlyph = "";

    /// <summary>A verdict tag: a word, a sign and a color (never color alone), with a hover explanation.</summary>
    public static Border Tag(Verdict verdict)
    {
        var (fg, bg, sign) = verdict switch
        {
            Verdict.Clean => ("OkBrush", "OkTagBrush", "✓"),
            Verdict.Suspect => ("WarnBrush", "WarnTagBrush", "?"),
            Verdict.Guilty => ("BadBrush", "BadTagBrush", "✕"),
            _ => ("MutedBrush", "InputBrush", "–"),
        };
        var text = Text($"{sign}  {VerdictText.Word(verdict)}", 12, fg);
        text.TextWrapping = TextWrapping.NoWrap;
        var tag = new Border
        {
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8, 3, 8, 3),
            BorderThickness = new Thickness(1),
            Child = text,
            ToolTip = VerdictText.Explain(verdict),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        tag.SetResourceReference(Border.BackgroundProperty, bg);
        tag.SetResourceReference(Border.BorderBrushProperty, fg);
        return tag;
    }

    /// <summary>A label on the left and a value on the right that wrap under each other when the card is narrow.</summary>
    public static WrapPanel Fact(string label, UIElement value, string? details = null)
    {
        var row = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        var l = Text(label, 14, "MutedBrush");
        l.MinWidth = 220;
        l.Margin = new Thickness(0, 2, 12, 0);
        row.Children.Add(l);
        row.Children.Add(value);
        if (details is not null) row.Children.Add(Info(details));
        return row;
    }
}
