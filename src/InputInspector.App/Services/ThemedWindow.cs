using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using InputInspector.Core;

namespace InputInspector.App.Services;

/// <summary>
/// Base for every window in the program. Family rules: the Windows title bar has the same color as the page, in light
/// and dark; text uses the program font; a window opens on the primary display (the main window) or centered on its
/// owner (dialogs). Dialogs never block the main window from being moved.
/// </summary>
public class ThemedWindow : Window
{
    public ThemedWindow()
    {
        SetResourceReference(BackgroundProperty, "BgBrush");
        SetResourceReference(ForegroundProperty, "TextBrush");
        SetResourceReference(FontFamilyProperty, "UiFont");
        FontSize = 14;
        UseLayoutRounding = true;
        TextOptionsHelper.Apply(this);
        SourceInitialized += (_, _) => PaintTitleBar();
        Theme.Changed += PaintTitleBar;
        Closed += (_, _) => Theme.Changed -= PaintTitleBar;
    }

    private void PaintTitleBar()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;
        var dark = Theme.IsLight ? 0 : 1;
        // Windows 10 (1809+): dark or light title bar. Windows 11 (22000+): the exact page color.
        DwmSetWindowAttribute(handle, DwmUseImmersiveDarkMode, ref dark, sizeof(int));
        var caption = Palette.TitleBarColor(Theme.IsLight);
        var text = Palette.TitleTextColor(Theme.IsLight);
        DwmSetWindowAttribute(handle, DwmCaptionColor, ref caption, sizeof(int));
        DwmSetWindowAttribute(handle, DwmTextColor, ref text, sizeof(int));
    }

    /// <summary>Puts the window in the middle of the primary display's work area, at most 92 % of it.</summary>
    public void PlaceOnPrimaryDisplay(double width, double height)
    {
        var area = SystemParameters.WorkArea; // the primary display, in device-independent pixels
        Width = Math.Min(width, area.Width * 0.92);
        Height = Math.Min(height, area.Height * 0.92);
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
    }

    private const int DwmUseImmersiveDarkMode = 20;
    private const int DwmCaptionColor = 35;
    private const int DwmTextColor = 36;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}

/// <summary>Sharp text: the typewriter font looks blurry with the default WPF text smoothing on small sizes.</summary>
internal static class TextOptionsHelper
{
    public static void Apply(DependencyObject element)
    {
        System.Windows.Media.TextOptions.SetTextFormattingMode(element, System.Windows.Media.TextFormattingMode.Display);
    }
}
