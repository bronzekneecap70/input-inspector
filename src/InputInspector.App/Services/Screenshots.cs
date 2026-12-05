using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using InputInspector.Core;

namespace InputInspector.App.Services;

/// <summary>
/// Layout check for test builds (family rule): "InputInspector.exe --screenshots &lt;folder&gt;" shows every page at three
/// window sizes (window, full screen wide, full screen tall) in dark and light, saves a PNG of each, then shows the
/// gear menu and the eight holiday costumes, and closes. Used by the build machine; it saves no settings.
/// </summary>
public static class Screenshots
{
    public static string? Folder { get; set; }

    public static bool Running => Folder is not null;

    private static readonly (string Name, int Width, int Height)[] Sizes =
    {
        ("1-window", 1280, 800),
        ("2-wide", 1920, 1040),
        ("3-tall", 1080, 1880),
    };

    public static async Task TakeAsync(MainWindow window, string folder)
    {
        Directory.CreateDirectory(folder);
        Log.Info("screenshots", "Start");
        // Windows does not let a window grow bigger than the build machine's screen, so the page moves into a Canvas
        // (no size limit) and gets the test size itself.
        var root = window.RootGrid;
        window.Content = null;
        var canvas = new Canvas();
        canvas.Children.Add(root);
        window.Content = canvas;

        foreach (var theme in new[] { ThemeChoice.Dark, ThemeChoice.Light })
        {
            Theme.Set(theme);
            foreach (var (size, w, h) in Sizes)
            {
                root.Width = w;
                root.Height = h;
                await Task.Delay(300);
                window.Relayout();
                foreach (var page in window.Pages)
                {
                    window.Open(page.Name);
                    await Task.Delay(900);
                    Save(window, Path.Combine(folder, $"{size}-{Key(theme)}-{page.Name.ToLowerInvariant()}.png"));
                }
                window.Open(window.Pages[0].Name);
                window.SettingsMenu.IsOpen = true;
                await Task.Delay(500);
                Save(window, Path.Combine(folder, $"{size}-{Key(theme)}-menu.png"));
                window.SettingsMenu.IsOpen = false;
            }
        }

        // Every keyboard size, dark, normal window.
        Theme.Set(ThemeChoice.Dark);
        root.Width = Sizes[0].Width;
        root.Height = Sizes[0].Height;
        await Task.Delay(300);
        window.Relayout();
        if (window.Pages.OfType<Views.KeyboardPage>().FirstOrDefault() is { } keyboard)
        {
            window.Open(keyboard.Name);
            foreach (var map in InputInspector.Core.Checks.KeyboardLayout.Maps)
            {
                keyboard.PickSize(map.Size);
                await Task.Delay(500);
                Save(window, Path.Combine(folder, $"5-keyboard-{map.Name.Replace("%", "").Replace(' ', '-').ToLowerInvariant()}.png"));
            }
            keyboard.PickSize(InputInspector.Core.Checks.KeyboardSize.Full);
            window.Open(window.Pages[0].Name);
        }

        // The "What's New" window after an update (family rule 24), dark and light.
        foreach (var theme in new[] { ThemeChoice.Dark, ThemeChoice.Light })
        {
            Theme.Set(theme);
            var dialog = new MessageDialog(window, WhatsNew.Title, WhatsNew.Text());
            dialog.Show();
            await Task.Delay(600);
            SaveDialog(dialog, Path.Combine(folder, $"6-whats-new-{Key(theme)}.png"));
            dialog.Close();
        }

        // Holiday costumes on the Overview page, dark, normal window.
        Theme.Set(ThemeChoice.Dark);
        root.Width = Sizes[0].Width;
        root.Height = Sizes[0].Height;
        await Task.Delay(300);
        window.Relayout();
        foreach (var holiday in Enum.GetValues<Holiday>().Where(h => h != Holiday.None))
        {
            HolidayCostume.Preview(holiday);
            await Task.Delay(700);
            Save(window, Path.Combine(folder, $"4-holiday-{Holidays.Key(holiday)}.png"));
        }
        Log.Info("screenshots", "Done");
        Application.Current.Shutdown(0);
    }

    private static string Key(ThemeChoice theme) => theme.ToString().ToLowerInvariant();

    /// <summary>The page on the window background, with the gear menu drawn on top when it is open (a popup is its own window).</summary>
    private static void Save(MainWindow window, string path)
    {
        window.UpdateLayout();
        var element = window.RootGrid;
        var size = new Rect(0, 0, element.ActualWidth, element.ActualHeight);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(window.Background, null, size);
            dc.DrawImage(Render(element, size.Width, size.Height), size);
            var menu = window.SettingsMenu;
            if (menu.IsOpen && menu.Child is FrameworkElement card && card.ActualWidth > 0)
            {
                var gear = window.Gear;
                var below = menu.Placement == System.Windows.Controls.Primitives.PlacementMode.Bottom;
                var at = gear.TranslatePoint(new Point(0, below ? gear.ActualHeight : -card.ActualHeight), element);
                dc.DrawImage(Render(card, card.ActualWidth, card.ActualHeight), new Rect(at, new Size(card.ActualWidth, card.ActualHeight)));
            }
        }
        var bitmap = Render(visual, size.Width, size.Height);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    /// <summary>A dialog's inside on its own background (the Windows frame is not part of the picture).</summary>
    private static void SaveDialog(Window dialog, string path)
    {
        dialog.UpdateLayout();
        if (dialog.Content is not FrameworkElement content || content.ActualWidth <= 0) return;
        var size = new Rect(0, 0, content.ActualWidth, content.ActualHeight);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(dialog.Background, null, size);
            dc.DrawImage(Render(content, size.Width, size.Height), size);
        }
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(Render(visual, size.Width, size.Height)));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    private static RenderTargetBitmap Render(Visual visual, double width, double height)
    {
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(width), (int)Math.Ceiling(height), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return bitmap;
    }
}
