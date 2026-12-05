using System.IO;
using System.Reflection;
using InputInspector.Core;

namespace InputInspector.App.Services;

/// <summary>
/// The program's own folder (%LOCALAPPDATA%\InputInspector) and the saved settings.
/// The program writes nowhere else.
/// </summary>
public static class AppData
{
    public static string Folder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "InputInspector");

    private static string SettingsFile => Path.Combine(Folder, "settings.json");

    public static string Version { get; } =
        typeof(AppData).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? "0.0.0";

    /// <summary>Set by --screenshots: nothing is saved, so the build machine run leaves no traces.</summary>
    public static bool ReadOnly { get; set; }

    private static AppSettings? _settings;

    public static AppSettings Settings => _settings ??= Load();

    public static void Save()
    {
        if (ReadOnly) return;
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(SettingsFile, Settings.ToJson());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn("settings", "Could not save settings: " + ex.Message);
        }
    }

    /// <summary>True when this PC had no settings file yet: the very first start (no "What's New" then).</summary>
    public static bool FirstStart { get; private set; }

    private static AppSettings Load()
    {
        FirstStart = !File.Exists(SettingsFile);
        try { return AppSettings.FromJson(File.Exists(SettingsFile) ? File.ReadAllText(SettingsFile) : null); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return new AppSettings(); }
    }

    /// <summary>A text file built into the .exe (font licenses).</summary>
    public static string ReadBuiltIn(string logicalName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var name = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => string.Equals(n.Replace('\\', '/'), logicalName, StringComparison.OrdinalIgnoreCase));
        using var stream = name is null ? null : assembly.GetManifestResourceStream(name);
        if (stream is null) return "";
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
