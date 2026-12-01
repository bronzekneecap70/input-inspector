using System.IO;
using System.Windows;
using System.Windows.Media;
using InputInspector.Core;
using Microsoft.Win32;

namespace InputInspector.App.Services;

/// <summary>
/// Light ("Case file") and dark ("Rainy night") colors. Every brush is used with DynamicResource, so the program
/// changes color at once. "Same as Windows" follows the Windows app mode; the program only READS that setting.
/// </summary>
public static class Theme
{
    public static event Action? Changed;

    public static bool IsLight { get; private set; }

    public static ThemeChoice Choice => AppData.Settings.Theme;

    public static void Start()
    {
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category == UserPreferenceCategory.General && Choice == ThemeChoice.Windows)
                Application.Current?.Dispatcher.BeginInvoke(Apply);
        };
        Apply();
    }

    public static void Set(ThemeChoice choice)
    {
        AppData.Settings.Theme = choice;
        AppData.Save();
        Log.Info("theme", choice.ToString());
        Apply();
    }

    public static string Name(ThemeChoice choice) => choice switch
    {
        ThemeChoice.Light => "Light",
        ThemeChoice.Dark => "Dark",
        _ => "Same as Windows",
    };

    private static void Apply()
    {
        IsLight = Choice switch
        {
            ThemeChoice.Light => true,
            ThemeChoice.Dark => false,
            _ => WindowsUsesLightApps(),
        };
        var resources = Application.Current.Resources;
        foreach (var (key, hex) in IsLight ? Palette.Light : Palette.Dark)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            resources[key] = brush;
        }
        Changed?.Invoke();
    }

    /// <summary>Reads the Windows setting "Choose your default app mode". Missing = dark.</summary>
    public static bool WindowsUsesLightApps()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value != 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }

    public static Brush Brush(string key) => (Brush)Application.Current.Resources[key];
}
