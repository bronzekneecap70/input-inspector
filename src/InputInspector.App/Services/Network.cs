using System.Net.NetworkInformation;
using System.Windows;

namespace InputInspector.App.Services;

/// <summary>
/// The Online/Offline switch. Input Inspector starts Offline and makes no connections. The user turns it Online
/// with the status button, or says yes when a bug report, a feature request or an update check asks for it.
/// Online only allows those three; the program still connects only when the user clicks.
/// </summary>
public static class Network
{
    public static event Action? Changed;

    public static bool Enabled => AppData.Settings.Online;

    /// <summary>Windows reports a network connection.</summary>
    public static bool Connected
    {
        get
        {
            try { return NetworkInterface.GetIsNetworkAvailable(); }
            catch (NetworkInformationException) { return false; }
        }
    }

    public static void SetEnabled(bool on)
    {
        if (AppData.Settings.Online == on) return;
        AppData.Settings.Online = on;
        AppData.Save();
        Log.Info("network", on ? "Online" : "Offline");
        Changed?.Invoke();
    }

    /// <summary>True when Online. When Offline, asks first; a yes turns the switch Online.</summary>
    public static bool Ask(Window owner, string what)
    {
        if (Enabled) return true;
        var yes = ConfirmDialog.Ask(owner, "Go Online?",
            $"To {what}, Input Inspector needs to go online. It is Offline now.\n\n" +
            "Online, it connects only when you click Send or Check for Updates. It never sends your name, your PC name or a device list. " +
            "Click Online next to the gear any time to go back Offline.",
            "Go Online", "Stay Offline");
        if (yes) SetEnabled(true);
        return yes;
    }
}
