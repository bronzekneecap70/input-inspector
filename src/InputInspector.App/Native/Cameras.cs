using System.IO;
using System.Management;
using Microsoft.Win32;

namespace InputInspector.App.Native;

/// <summary>A camera that Windows knows. Problem is null when Windows reports it as working.</summary>
public sealed record CameraInfo(string Name, string? Problem);

/// <summary>Who may use the camera, from the Windows privacy settings (read only).</summary>
public sealed record CameraAccess(bool DeviceAllowed, bool AppsAllowed, bool DesktopAppsAllowed, IReadOnlyList<string> InUseBy);

/// <summary>Reads the camera list and the camera privacy settings. Changes nothing.</summary>
public static class Cameras
{
    public static IReadOnlyList<CameraInfo> List()
    {
        var result = new List<CameraInfo>();
        try
        {
            using var search = new ManagementObjectSearcher(
                "SELECT Name, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE PNPClass = 'Camera' OR PNPClass = 'Image'");
            foreach (var item in search.Get())
            {
                using (item)
                {
                    var name = item["Name"] as string ?? "Camera";
                    var code = item["ConfigManagerErrorCode"] is uint c ? c : 0;
                    // Code 45: a camera that was plugged in once but is not connected now. Windows keeps it in the
                    // list; it is not a fault, so it is left out (else an old, unplugged camera shows as GUILTY).
                    if (code == NotConnected) continue;
                    result.Add(new CameraInfo(name, Problem(code)));
                }
            }
        }
        catch (Exception ex) // WMI can fail in many ways; the page then shows "No camera found" instead of hanging
        {
            Services.Log.Warn("webcam", "Camera list not readable: " + ex.Message);
        }
        return result;
    }

    /// <summary>Device Manager problem codes in plain words.</summary>
    private static string? Problem(uint code) => code switch
    {
        0 => null,
        22 => "Turned off in Device Manager.",
        28 => "No driver is installed.",
        10 => "Windows cannot start it.",
        24 => "Not connected, or not ready.",
        _ => $"Windows reports a problem (code {code}).",
    };

    private const uint NotConnected = 45;

    private const string Store = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\webcam";

    public static CameraAccess Access()
    {
        var device = ReadValue(Registry.LocalMachine, Store) != "Deny";
        var apps = ReadValue(Registry.CurrentUser, Store) != "Deny";
        var desktop = ReadValue(Registry.CurrentUser, Store + @"\NonPackaged") != "Deny";
        return new CameraAccess(device, apps, desktop, InUse());
    }

    private static string? ReadValue(RegistryKey root, string path)
    {
        try
        {
            using var key = root.OpenSubKey(path);
            return key?.GetValue("Value") as string;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { return null; }
    }

    /// <summary>Desktop programs that have the camera open now (Windows writes a start time and no stop time).</summary>
    private static IReadOnlyList<string> InUse()
    {
        var names = new List<string>();
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(Store + @"\NonPackaged");
            if (key is null) return names;
            foreach (var sub in key.GetSubKeyNames())
            {
                using var app = key.OpenSubKey(sub);
                if (app?.GetValue("LastUsedTimeStop") is long stop && stop == 0 && app.GetValue("LastUsedTimeStart") is long start && start > 0)
                    names.Add(Path.GetFileNameWithoutExtension(sub.Replace('#', '\\')));
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { }
        return names;
    }
}
