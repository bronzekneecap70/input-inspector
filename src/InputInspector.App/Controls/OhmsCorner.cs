using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using InputInspector.App.Art;
using InputInspector.App.Services;
using InputInspector.Core;

namespace InputInspector.App.Controls;

/// <summary>
/// Detective Ohms in the bottom-right corner: an idle two-step bounce and an 8-bit speech bubble that pops in and
/// types its text. The bubble sits above him (tall column) or on his left (low strip under the page).
/// When Windows animations are off, he stands still and the text shows at once.
/// </summary>
public sealed class OhmsCorner : Grid
{
    private static readonly double[] PopSteps = { 0.55, 0.85, 1.06, 1.0 };

    private readonly OhmsSprite _sprite = new();
    private readonly TranslateTransform _bob = new();
    private readonly Border _bubble;
    private readonly TextBlock _text;
    private readonly ScaleTransform _bubbleScale = new(1, 1);
    private readonly Canvas _tail;
    private readonly DispatcherTimer _bounce = new() { Interval = TimeSpan.FromMilliseconds(450) };
    private readonly DispatcherTimer _pop = new() { Interval = TimeSpan.FromMilliseconds(45) };
    private readonly DispatcherTimer _type = new() { Interval = TimeSpan.FromMilliseconds(24) };
    private readonly DispatcherTimer _idle = new();
    private readonly Random _random = new();
    private string _full = "";
    private int _shown;
    private int _popStep;
    private bool _up;
    private bool _beside;
    private string? _lastIdle;

    public const double BubbleWidth = 250;

    public OhmsCorner()
    {
        IsHitTestVisible = false;
        Focusable = false;
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Bottom;

        _sprite.RenderTransform = _bob;
        _sprite.HorizontalAlignment = HorizontalAlignment.Right;
        _sprite.VerticalAlignment = VerticalAlignment.Bottom;

        _text = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            FontSize = 21,
            LineHeight = 20,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
        };
        _text.SetResourceReference(TextBlock.FontFamilyProperty, "BubbleFont");
        _text.SetResourceReference(TextBlock.ForegroundProperty, "InkBrush");

        // 8-bit frame: silver outer line, ink inner line, square corners.
        var inner = new Border { BorderThickness = new Thickness(3), Padding = new Thickness(12, 9, 12, 10), Child = _text };
        inner.SetResourceReference(Border.BorderBrushProperty, "InkBrush");
        inner.SetResourceReference(Border.BackgroundProperty, "BubbleBrush");
        _bubble = new Border
        {
            BorderThickness = new Thickness(3),
            Child = inner,
            Width = BubbleWidth,
            SnapsToDevicePixels = true,
            RenderTransform = _bubbleScale,
            Visibility = Visibility.Hidden,
        };
        _bubble.SetResourceReference(Border.BorderBrushProperty, "SteelBrush");
        _tail = Tail();

        _bounce.Tick += (_, _) => { _up = !_up; _bob.Y = _up ? -5 : 0; };
        _pop.Tick += OnPop;
        _type.Tick += OnType;
        _idle.Tick += (_, _) => SayIdle();
        Loaded += (_, _) =>
        {
            if (Animate) _bounce.Start();
            NextIdleTimer();
            HolidayCostume.Changed += OnHoliday;
        };
        Unloaded += (_, _) =>
        {
            _bounce.Stop(); _pop.Stop(); _type.Stop(); _idle.Stop();
            HolidayCostume.Changed -= OnHoliday;
        };
        Place(false);
    }

    private static bool Animate => SystemParameters.ClientAreaAnimation && !Screenshots.Running;

    /// <summary>Bubble above (false) or on the left (true).</summary>
    public void Place(bool beside)
    {
        _beside = beside;
        Children.Clear();
        RowDefinitions.Clear();
        ColumnDefinitions.Clear();
        (_bubble.Parent as Panel)?.Children.Remove(_bubble);
        (_tail.Parent as Panel)?.Children.Remove(_tail);
        var bubbleBox = new StackPanel { Orientation = beside ? Orientation.Horizontal : Orientation.Vertical };
        bubbleBox.Children.Add(_bubble);
        bubbleBox.Children.Add(_tail);
        _tail.LayoutTransform = beside ? new RotateTransform(-90) : Transform.Identity;
        if (beside)
        {
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bubbleBox.VerticalAlignment = VerticalAlignment.Top;
            bubbleBox.Margin = new Thickness(0, 4, 2, 0);
            _tail.VerticalAlignment = VerticalAlignment.Top;
            _tail.Margin = new Thickness(-3, 18, 0, 0);
            _bubbleScale.CenterX = BubbleWidth;
            _bubbleScale.CenterY = 20;
            SetColumn(_sprite, 1);
        }
        else
        {
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            bubbleBox.HorizontalAlignment = HorizontalAlignment.Right;
            _tail.HorizontalAlignment = HorizontalAlignment.Right;
            _tail.Margin = new Thickness(0, -3, OhmsArt.HeadFromRight * _sprite.Scale - 9, 0);
            _bubbleScale.CenterX = BubbleWidth * 0.75;
            _bubbleScale.CenterY = 60;
            SetRow(_sprite, 1);
        }
        Children.Add(bubbleBox);
        Children.Add(_sprite);
    }

    /// <summary>
    /// Family rule: the full body is about 1/4 of the window's inner height, kept between 180 and 300 px,
    /// at the largest whole pixel scale that fits.
    /// </summary>
    public static double ScaleFor(double innerHeight, int rows)
    {
        var target = Math.Clamp(innerHeight / 4, 180, 300);
        var scale = Math.Floor(target / rows);
        if (scale * rows < 180) scale = Math.Ceiling(180.0 / rows);
        if (scale * rows > 300) scale = Math.Floor(300.0 / rows);
        return Math.Max(1, scale);
    }

    public void FitTo(double innerHeight)
    {
        var scale = ScaleFor(innerHeight, OhmsSprite.BaseRows);
        if (scale == _sprite.Scale) return;
        _sprite.Scale = scale;
        Place(_beside);
    }

    public double SpriteWidth => _sprite.DesiredSize.Width > 0 ? _sprite.DesiredSize.Width : OhmsArt.None[0].Length * _sprite.Scale;

    /// <summary>Shows a new line in the bubble (in capital letters).</summary>
    public void Say(string text)
    {
        _pop.Stop();
        _type.Stop();
        _full = text.ToUpperInvariant();
        _bubble.Visibility = Visibility.Visible;
        if (!Animate)
        {
            _bubbleScale.ScaleX = _bubbleScale.ScaleY = 1;
            _text.Text = _full;
            return;
        }
        // Keep the bubble at its full size while the text types (no jumping).
        _text.Text = _full;
        _text.Measure(new Size(BubbleWidth - 30, double.PositiveInfinity));
        _text.MinHeight = _text.DesiredSize.Height;
        _text.Text = "";
        _shown = 0;
        _popStep = 0;
        _bubbleScale.ScaleX = _bubbleScale.ScaleY = PopSteps[0];
        _pop.Start();
        NextIdleTimer();
    }

    private void SayIdle()
    {
        var holiday = HolidayCostume.Current;
        var lines = OhmsQuotes.ForHoliday(holiday);
        // Near a holiday, about every third idle line is a holiday line.
        var line = lines.Count > 0 && _random.Next(3) == 0 ? lines[_random.Next(lines.Count)] : OhmsQuotes.NextIdle(_random, _lastIdle);
        _lastIdle = line;
        Say(line);
    }

    private void OnHoliday()
    {
        var lines = OhmsQuotes.ForHoliday(HolidayCostume.Current);
        if (lines.Count > 0) Say(lines[0]);
    }

    /// <summary>A new idle line every 30 to 60 seconds.</summary>
    private void NextIdleTimer()
    {
        _idle.Stop();
        if (Screenshots.Running) return;
        _idle.Interval = TimeSpan.FromSeconds(_random.Next(30, 61));
        _idle.Start();
    }

    private void OnPop(object? sender, EventArgs e)
    {
        _popStep++;
        if (_popStep >= PopSteps.Length)
        {
            _pop.Stop();
            _type.Start();
            return;
        }
        _bubbleScale.ScaleX = _bubbleScale.ScaleY = PopSteps[_popStep];
    }

    private void OnType(object? sender, EventArgs e)
    {
        _shown = Math.Min(_full.Length, _shown + 2);
        _text.Text = _full[.._shown];
        if (_shown >= _full.Length) _type.Stop();
    }

    /// <summary>A stair-step tail that points down at his head.</summary>
    private static Canvas Tail()
    {
        var canvas = new Canvas { Width = 18, Height = 12, SnapsToDevicePixels = true };
        void Box(double left, double top, double w, string brush)
        {
            var r = new System.Windows.Shapes.Rectangle { Width = w, Height = 3 };
            r.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, brush);
            Canvas.SetLeft(r, left);
            Canvas.SetTop(r, top);
            canvas.Children.Add(r);
        }
        Box(0, 0, 18, "InkBrush");
        Box(3, 0, 12, "BubbleBrush");
        Box(3, 3, 12, "InkBrush");
        Box(6, 3, 6, "BubbleBrush");
        Box(6, 6, 6, "InkBrush");
        Box(9, 9, 3, "SteelBrush");
        return canvas;
    }
}
