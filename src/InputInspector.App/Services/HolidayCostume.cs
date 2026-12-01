using System.Windows;
using System.Windows.Threading;
using InputInspector.Core;

namespace InputInspector.App.Services;

/// <summary>
/// Ohms' holiday costume. Uses only the PC clock. "--holiday=&lt;name&gt;" forces one costume (preview and screenshots).
/// The user can turn costumes off in the gear menu.
/// </summary>
public static class HolidayCostume
{
    private static Holiday? _forced;
    private static DispatcherTimer? _timer;

    public static event Action? Changed;

    public static Holiday Current { get; private set; }

    public static void Start(string[] args)
    {
        foreach (var arg in args)
            if (arg.StartsWith("--holiday=", StringComparison.OrdinalIgnoreCase))
                _forced = Holidays.Parse(arg["--holiday=".Length..]);
        Update();
        // The date can change while the program is open (it is left open overnight).
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(10) };
        _timer.Tick += (_, _) => Update();
        _timer.Start();
    }

    public static bool Enabled
    {
        get => AppData.Settings.HolidayCostumes;
        set
        {
            AppData.Settings.HolidayCostumes = value;
            AppData.Save();
            Log.Info("holiday", value ? "Costumes on" : "Costumes off");
            Update();
        }
    }

    /// <summary>Shows one costume now (screenshots).</summary>
    public static void Preview(Holiday holiday)
    {
        _forced = holiday;
        Update();
    }

    private static void Update()
    {
        var next = _forced ?? (Enabled ? Holidays.Active(DateOnly.FromDateTime(DateTime.Now)) : Holiday.None);
        if (next == Current) return;
        Current = next;
        Log.Info("holiday", "Costume: " + Current);
        Changed?.Invoke();
    }
}
