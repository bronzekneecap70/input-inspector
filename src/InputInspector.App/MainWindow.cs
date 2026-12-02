using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using InputInspector.App.Controls;
using InputInspector.App.Services;
using InputInspector.App.Views;
using InputInspector.Core;

namespace InputInspector.App;

/// <summary>
/// The main window. Family layout: the app name top left, tabs below it, Offline status and the gear next to each
/// other, the page in the middle, Detective Ohms bottom right in his own column. In a narrow window he moves under the
/// page; in a tall window the sidebar becomes a top bar. He never covers a button.
/// </summary>
public sealed class MainWindow : ThemedWindow, IPageHost
{
    private const double WideEnoughForColumn = 1180;

    private readonly List<CheckPage> _pages;
    private readonly Dictionary<CheckPage, RadioButton> _tabs = new();
    private readonly Grid _root = new();
    private readonly Grid _body = new();
    private readonly Border _sidebar = new();
    private readonly Border _topBar = new();
    private readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    private readonly ContentControl _page = new();
    private readonly OhmsCorner _ohms = new();
    private readonly TextBlock _name = new() { Text = "Input Inspector", FontSize = 24, TextWrapping = TextWrapping.Wrap };
    private readonly Panel _tabPanel = new StackPanel();
    private readonly Popup _menu = new() { StaysOpen = false, AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade };
    private readonly Button _gear;
    private readonly Button _status;
    private CheckPage? _current;
    private string? _layout;

    public MainWindow()
    {
        Title = "Input Inspector";
        // BitmapFrame keeps every size in the .ico, so Windows takes the big one for the taskbar (BitmapImage gave only the first, small one).
        Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Assets/app.ico"));
        MinWidth = 520;
        MinHeight = 520;
        PlaceOnPrimaryDisplay(1280, 820);

        _pages = new List<CheckPage> { new OverviewPage(this), new MousePage(this), new KeyboardPage(this), new ControllerPage(this), new WebcamPage(this) };
        _name.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        _gear = GearButton();
        _status = StatusButton();
        Network.Changed += RefreshStatus;
        System.Net.NetworkInformation.NetworkChange.NetworkAvailabilityChanged += (_, _) => Dispatcher.BeginInvoke(new Action(RefreshStatus));
        RefreshStatus();
        _menu.Child = BuildMenu();
        _menu.PlacementTarget = _gear;

        foreach (var page in _pages)
        {
            var tab = new RadioButton { GroupName = "tabs", Content = TabContent(page), Margin = new Thickness(0, 0, 0, 4) };
            tab.SetResourceReference(StyleProperty, "TabButton");
            tab.Checked += (_, _) => Show(page);
            _tabs[page] = tab;
        }

        _sidebar.SetResourceReference(Border.BackgroundProperty, "SidebarBrush");
        _topBar.SetResourceReference(Border.BackgroundProperty, "SidebarBrush");
        _scroll.Content = _page;
        _page.Margin = new Thickness(36, 30, 36, 24);
        _page.HorizontalAlignment = HorizontalAlignment.Left;
        // The page gets the visible width (not its content's width), so cards can choose 1 or 2 columns. At most 1300 px.
        _scroll.SizeChanged += (_, e) => _page.Width = Math.Max(300, Math.Min(1300, e.NewSize.Width - 12 - 72)); // 12 = scroll bar

        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) });
        _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _root.Children.Add(Stripe());
        Grid.SetRow(_body, 1);
        _root.Children.Add(_body);
        Content = _root;

        SizeChanged += (_, _) => Relayout();
        Loaded += (_, _) =>
        {
            _tabs[_pages[0]].IsChecked = true;
            Relayout();
            _ohms.Say(OhmsQuotes.ForHoliday(HolidayCostume.Current) is { Count: > 0 } h ? h[0] : OhmsQuotes.Catchphrases[0]);
            Log.Info("window", $"Open {ActualWidth:0}x{ActualHeight:0}");
            if (Screenshots.Folder is { } folder) _ = Screenshots.TakeAsync(this, folder);
            else if (ProgramUpdate.JustUpdated) MessageDialog.Show(this, "Updated", $"Input Inspector is now version {AppData.Version}.");
        };
    }

    public Grid RootGrid => _root;
    public Popup SettingsMenu => _menu;
    public Button Gear => _gear;
    public IReadOnlyList<CheckPage> Pages => _pages;

    public HwndSource? Source => PresentationSource.FromVisual(this) as HwndSource;

    public void Say(string text) => _ohms.Say(text);

    public void Open(string pageName)
    {
        var page = _pages.FirstOrDefault(p => p.Name == pageName);
        if (page is not null) _tabs[page].IsChecked = true;
    }

    private void Show(CheckPage page)
    {
        if (_current == page) return;
        _current?.OnHidden();
        _current = page;
        _page.Content = page.View;
        _scroll.ScrollToTop();
        page.OnShown();
        _ohms.Say(OhmsQuotes.ForTab(page.Name));
        Log.Info("page", page.Name);
    }

    // ---------- layout ----------

    /// <summary>Wide: sidebar + page + Ohms column. Narrow: sidebar + page, Ohms under the page. Tall: top bar.</summary>
    public void Relayout()
    {
        var width = _body.ActualWidth > 0 ? _body.ActualWidth : Width;
        var height = _body.ActualHeight > 0 ? _body.ActualHeight : Height;
        _ohms.FitTo(height);
        var layout = height > width * 1.15 ? "tall" : width >= WideEnoughForColumn ? "wide" : "narrow";
        if (layout == _layout) return;
        _layout = layout;

        Detach(_name, _tabPanel, _status, _gear, _scroll, _ohms);
        _body.Children.Clear();
        _body.RowDefinitions.Clear();
        _body.ColumnDefinitions.Clear();
        _tabPanel.Children.Clear();

        var tabs = layout == "tall" ? (Panel)new WrapPanel() : new StackPanel();
        foreach (var tab in _tabs.Values)
        {
            if (tab.Parent is Panel old) old.Children.Remove(tab);
            tab.Margin = layout == "tall" ? new Thickness(0, 0, 6, 6) : new Thickness(0, 0, 0, 4);
            tab.HorizontalContentAlignment = layout == "tall" ? HorizontalAlignment.Center : HorizontalAlignment.Left;
            tabs.Children.Add(tab);
        }
        _tabPanel.Children.Add(tabs);

        var statusRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        statusRow.Children.Add(_status);
        statusRow.Children.Add(_gear);

        if (layout == "tall")
        {
            _body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var bar = new Grid { Margin = new Thickness(24, 16, 24, 10) };
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bar.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            bar.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            bar.Children.Add(_name);
            Grid.SetColumn(statusRow, 1);
            bar.Children.Add(statusRow);
            Grid.SetRow(_tabPanel, 1);
            Grid.SetColumnSpan(_tabPanel, 2);
            _tabPanel.Margin = new Thickness(0, 14, 0, 0);
            bar.Children.Add(_tabPanel);
            _topBar.Child = bar;
            _body.Children.Add(_topBar);
            Grid.SetRow(_scroll, 1);
            _body.Children.Add(_scroll);
            Grid.SetRow(_ohms, 2);
            _ohms.Margin = new Thickness(0, 4, 24, 14);
            _ohms.Place(beside: true);
            _body.Children.Add(_ohms);
            _menu.Placement = PlacementMode.Bottom;
        }
        else
        {
            _body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(230) });
            _body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var side = new DockPanel { Margin = new Thickness(20, 22, 16, 18), LastChildFill = true };
            // Family layout (Sensei): the name, then Online/Offline and the gear on one line, then the tabs.
            DockPanel.SetDock(_name, Dock.Top);
            side.Children.Add(_name);
            statusRow.Margin = new Thickness(0, 12, 0, 0);
            DockPanel.SetDock(statusRow, Dock.Top);
            side.Children.Add(statusRow);
            _tabPanel.Margin = new Thickness(0, 22, 0, 0);
            side.Children.Add(_tabPanel);
            _sidebar.Child = side;
            _body.Children.Add(_sidebar);
            _menu.Placement = PlacementMode.Bottom;

            if (layout == "wide")
            {
                _body.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                Grid.SetColumn(_scroll, 1);
                _body.Children.Add(_scroll);
                Grid.SetColumn(_ohms, 2);
                _ohms.Margin = new Thickness(0, 0, 24, 18);
                _ohms.Place(beside: false);
                _body.Children.Add(_ohms);
            }
            else
            {
                _body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                _body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Grid.SetRowSpan(_sidebar, 2);
                Grid.SetColumn(_scroll, 1);
                _body.Children.Add(_scroll);
                Grid.SetColumn(_ohms, 1);
                Grid.SetRow(_ohms, 1);
                _ohms.Margin = new Thickness(0, 4, 24, 14);
                _ohms.Place(beside: true);
                _body.Children.Add(_ohms);
            }
        }
        Log.Info("window", $"Layout {layout}");
    }

    private static void Detach(params FrameworkElement[] elements)
    {
        foreach (var e in elements)
        {
            switch (e.Parent)
            {
                case Panel p: p.Children.Remove(e); break;
                case Decorator d: d.Child = null; break;
                case ContentControl c: c.Content = null; break;
            }
            Grid.SetRow(e, 0); Grid.SetColumn(e, 0); Grid.SetRowSpan(e, 1); Grid.SetColumnSpan(e, 1);
        }
    }

    // ---------- pieces ----------

    private static UIElement Stripe()
    {
        var stripe = new UniformGrid { Rows = 4, Columns = 1 };
        foreach (var hex in Palette.Stripe)
            stripe.Children.Add(new Rectangle { Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)) });
        return stripe;
    }

    private static object TabContent(CheckPage page)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        var icon = Ui.Icon(page.Glyph, 16, "MutedBrush");
        icon.Margin = new Thickness(0, 0, 10, 0);
        icon.SetBinding(TextBlock.ForegroundProperty, new System.Windows.Data.Binding("Foreground")
            { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(RadioButton), 1) });
        row.Children.Add(icon);
        row.Children.Add(new TextBlock { Text = page.Name, FontSize = 15, VerticalAlignment = VerticalAlignment.Center });
        return row;
    }

    /// <summary>
    /// Family item: the Online/Offline switch, next to the gear. Offline at first; a click asks before going online,
    /// and a click while Online goes back Offline at once.
    /// </summary>
    private Button StatusButton()
    {
        var b = new Button { Padding = new Thickness(10, 6, 12, 6), Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center };
        b.SetResourceReference(StyleProperty, "GhostButton");
        b.Click += (_, _) =>
        {
            if (Network.Enabled)
            {
                Network.SetEnabled(false);
                Say("Offline now. No more phone calls. Good for quiet work.");
            }
            else if (Network.Ask(this, "send reports and check for updates"))
            {
                Say("Online now. But I call nobody unless you say so, da.");
            }
        };
        return b;
    }

    private void RefreshStatus()
    {
        var (text, brush, tip) = !Network.Enabled
            ? ("Offline", "MutedBrush", "Offline: Input Inspector makes no connections. Click to go online (it asks first).")
            : !Network.Connected
                ? ("No connection", "BadBrush", "Online is on, but Windows has no internet connection. Click to go Offline.")
                : ("Online", "OkBrush", "Online: Input Inspector may send a bug report or check for updates, only when you click. Click to go Offline.");
        var dot = new Ellipse { Width = 9, Height = 9, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center };
        dot.SetResourceReference(Shape.FillProperty, brush);
        var label = Ui.Text(text, 13, brush);
        label.VerticalAlignment = VerticalAlignment.Center;
        var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(dot);
        row.Children.Add(label);
        _status.Content = row;
        _status.ToolTip = tip;
    }

    private Button GearButton()
    {
        var gear = new Button { Content = Ui.Icon(Ui.GearGlyph, 17, "TextBrush"), Padding = new Thickness(8, 6, 8, 6), ToolTip = "Settings", VerticalAlignment = VerticalAlignment.Center };
        gear.SetResourceReference(StyleProperty, "GhostButton");
        gear.Click += (_, _) => _menu.IsOpen = !_menu.IsOpen;
        return gear;
    }

    private FrameworkElement BuildMenu()
    {
        var box = new StackPanel { Width = 260 };
        box.Children.Add(Ui.Muted("Theme", 12).WithMargin(0, 0, 0, 6));
        foreach (var choice in new[] { ThemeChoice.Windows, ThemeChoice.Dark, ThemeChoice.Light })
        {
            var option = new RadioButton { Content = Theme.Name(choice), GroupName = "theme", IsChecked = Theme.Choice == choice, Margin = new Thickness(0, 0, 0, 2) };
            option.SetResourceReference(StyleProperty, "TabButton");
            option.Checked += (_, _) => { if (Theme.Choice != choice) Theme.Set(choice); };
            Theme.Changed += () => option.IsChecked = Theme.Choice == choice;
            box.Children.Add(option);
        }
        var costumes = new CheckBox { Content = "Holiday costumes", IsChecked = HolidayCostume.Enabled, Margin = new Thickness(4, 10, 0, 6),
            ToolTip = "Detective Ohms dresses up from a week before a holiday to the day after it. Uses only your PC's clock." };
        costumes.Click += (_, _) => HolidayCostume.Enabled = costumes.IsChecked == true;
        box.Children.Add(costumes);
        box.Children.Add(Divider());
        box.Children.Add(MenuButton("Report a Bug", () => { if (Network.Ask(this, "send a bug report")) new ReportDialog(this, "report").ShowDialog(); }));
        box.Children.Add(MenuButton("Request a Feature", () => { if (Network.Ask(this, "send a feature request")) new ReportDialog(this, "idea").ShowDialog(); }));
        box.Children.Add(MenuButton("Check for Updates", () => { if (Network.Ask(this, "check for updates")) new UpdateDialog(this).ShowDialog(); }));
        box.Children.Add(MenuButton("Open Logs Folder", OpenLogs));
        box.Children.Add(MenuButton("About Input Inspector", () => new AboutDialog(this).ShowDialog()));
        var card = new Border { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Padding = new Thickness(12), Margin = new Thickness(0, 6, 0, 6), Child = box };
        card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        return card;
    }

    private static Border Divider()
    {
        var line = new Border { Height = 1, Margin = new Thickness(0, 6, 0, 8) };
        line.SetResourceReference(Border.BackgroundProperty, "LineBrush");
        return line;
    }

    private Button MenuButton(string text, Action action)
    {
        var b = new Button { Content = text, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 4), BorderThickness = new Thickness(0) };
        b.SetResourceReference(StyleProperty, "GhostButton");
        b.Click += (_, _) => { _menu.IsOpen = false; action(); };
        return b;
    }

    private static void OpenLogs()
    {
        try
        {
            System.IO.Directory.CreateDirectory(Log.Folder);
            Process.Start(new ProcessStartInfo(Log.Folder) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or System.IO.IOException or UnauthorizedAccessException)
        {
            Log.Warn("logs", ex.Message);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _current?.OnHidden();
        base.OnClosed(e);
    }
}
