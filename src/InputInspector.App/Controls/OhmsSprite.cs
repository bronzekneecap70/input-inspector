using System.Windows;
using System.Windows.Media;
using InputInspector.App.Art;
using InputInspector.App.Services;
using InputInspector.Core;

namespace InputInspector.App.Controls;

/// <summary>
/// Draws Detective Ohms' full-body pixel sprite at a whole-number scale, so the pixels stay sharp.
/// Near a holiday he wears his costume (see <see cref="HolidayCostume"/>).
/// </summary>
public sealed class OhmsSprite : FrameworkElement
{
    public static readonly DependencyProperty ScaleProperty = DependencyProperty.Register(
        nameof(Scale), typeof(double), typeof(OhmsSprite),
        new FrameworkPropertyMetadata(4.0, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public double Scale { get => (double)GetValue(ScaleProperty); set => SetValue(ScaleProperty, value); }

    private sealed record Look(string[] Rows, Dictionary<char, StreamGeometry> Layers);

    private static readonly Dictionary<Holiday, Look> Looks = new();
    private static readonly Dictionary<char, Brush> Brushes = new();

    /// <summary>The normal (no costume) height in sprite pixels, for the size rule.</summary>
    public static int BaseRows => OhmsArt.None.Length;

    public OhmsSprite()
    {
        SnapsToDevicePixels = true;
        RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
        Loaded += (_, _) => HolidayCostume.Changed += OnCostumeChanged;
        Unloaded += (_, _) => HolidayCostume.Changed -= OnCostumeChanged;
    }

    private void OnCostumeChanged()
    {
        InvalidateMeasure();
        InvalidateVisual();
    }

    private static Look LookFor(Holiday holiday)
    {
        if (Looks.TryGetValue(holiday, out var look)) return look;
        var rows = holiday switch
        {
            Holiday.Halloween => OhmsArt.Halloween,
            Holiday.Christmas => OhmsArt.Christmas,
            Holiday.NewYear => OhmsArt.NewYear,
            Holiday.Valentine => OhmsArt.Valentine,
            Holiday.StPatrick => OhmsArt.StPatrick,
            Holiday.Easter => OhmsArt.Easter,
            Holiday.July4 => OhmsArt.July4,
            Holiday.Thanksgiving => OhmsArt.Thanksgiving,
            _ => OhmsArt.None,
        };
        look = new Look(rows, BuildLayers(rows));
        Looks[holiday] = look;
        return look;
    }

    private Look Current => LookFor(HolidayCostume.Current);

    protected override Size MeasureOverride(Size available) =>
        new(Current.Rows[0].Length * Scale, Current.Rows.Length * Scale);

    protected override void OnRender(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(Scale, Scale));
        foreach (var (c, geometry) in Current.Layers) dc.DrawGeometry(BrushFor(c), null, geometry);
        dc.Pop();
    }

    private static Brush BrushFor(char c)
    {
        if (Brushes.TryGetValue(c, out var brush)) return brush;
        var rgb = OhmsArt.Colors[c];
        brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
        brush.Freeze();
        Brushes[c] = brush;
        return brush;
    }

    /// <summary>One geometry per color, one rectangle per run of same-colored pixels (built once per look).</summary>
    private static Dictionary<char, StreamGeometry> BuildLayers(string[] rows)
    {
        var geometries = new Dictionary<char, StreamGeometry>();
        var contexts = new Dictionary<char, StreamGeometryContext>();
        for (var y = 0; y < rows.Length; y++)
        {
            var row = rows[y];
            var x = 0;
            while (x < row.Length)
            {
                var c = row[x];
                if (c == '.') { x++; continue; }
                var run = 1;
                while (x + run < row.Length && row[x + run] == c) run++;
                if (!contexts.TryGetValue(c, out var ctx))
                {
                    var g = new StreamGeometry();
                    geometries[c] = g;
                    contexts[c] = ctx = g.Open();
                }
                ctx.BeginFigure(new Point(x, y), true, true);
                ctx.PolyLineTo(new[] { new Point(x + run, y), new Point(x + run, y + 1), new Point(x, y + 1) }, false, false);
                x += run;
            }
        }
        foreach (var (c, ctx) in contexts)
        {
            ctx.Close();
            geometries[c].Freeze();
        }
        return geometries;
    }
}
