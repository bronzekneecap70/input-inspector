using System.Text.Json;

namespace InputInspector.Core;

public enum ThemeChoice { Windows, Dark, Light }

/// <summary>The user's choices, saved as settings.json in the program's own folder.</summary>
public sealed class AppSettings
{
    public ThemeChoice Theme { get; set; } = ThemeChoice.Windows;

    public bool HolidayCostumes { get; set; } = true;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    /// <summary>Reads saved settings. A broken or missing file gives the defaults.</summary>
    public static AppSettings FromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new AppSettings();
        try { return JsonSerializer.Deserialize<AppSettings>(json, Options) ?? new AppSettings(); }
        catch (JsonException) { return new AppSettings(); }
    }
}
