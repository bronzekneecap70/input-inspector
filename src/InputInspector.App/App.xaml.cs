using System.IO;
using System.Windows;
using System.Windows.Threading;
using InputInspector.App.Services;

namespace InputInspector.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Layout check for test builds: "--screenshots <folder>" saves every page at three sizes and closes.
        var shots = Array.IndexOf(e.Args, "--screenshots");
        if (shots >= 0 && shots + 1 < e.Args.Length)
        {
            Screenshots.Folder = Path.GetFullPath(e.Args[shots + 1]);
            AppData.ReadOnly = true;
        }

        DispatcherUnhandledException += OnUnhandledException;
        Log.CleanUpOldFiles();
        Log.Info("app", $"Start, version {AppData.Version}, {Environment.OSVersion.VersionString}");
        Exit += (_, args) => Log.Info("app", $"Close, code {args.ApplicationExitCode}");
        ProgramUpdate.JustUpdated = e.Args.Contains(ProgramUpdate.UpdatedArgument);
        ProgramUpdate.CleanUpAfterUpdate(); // also after an update start that was cut short
        Theme.Start();
        HolidayCostume.Start(e.Args);
        base.OnStartup(e);

        var window = new global::InputInspector.App.MainWindow();
        MainWindow = window;
        window.Show();
    }

    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var root = e.Exception;
        while (root.InnerException is not null) root = root.InnerException;
        Log.Error("app", e.Exception);
        e.Handled = true;
        if (Screenshots.Running) return; // the build machine run keeps going; the log has the error
        var window = Current?.MainWindow;
        var fatal = window is null || !window.IsLoaded;
        var text = $"{root.GetType().Name}: {root.Message}\n\nDetails are in the log (gear menu > Open Logs Folder). " +
                   "Nothing on your PC was changed." + (fatal ? " The program will now close." : "");
        try
        {
            if (window is not null && window.IsLoaded) MessageDialog.Show(window, "Something went wrong", text);
            else MessageBox.Show(text, "Input Inspector", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch
        {
            MessageBox.Show(text, "Input Inspector", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        if (fatal) Current?.Shutdown(1);
    }
}
