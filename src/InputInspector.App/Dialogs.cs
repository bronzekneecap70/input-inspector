using System.Windows;
using System.Windows.Controls;
using InputInspector.App.Services;
using InputInspector.App.Views;
using InputInspector.Core;

namespace InputInspector.App;

/// <summary>
/// Base for the program's dialogs: plain (not animated), centered on the main window, sized to fit the text
/// (text wraps, the window grows), with the buttons in a WrapPanel at the bottom.
/// </summary>
public class Dialog : ThemedWindow
{
    protected readonly StackPanel Body = new();
    protected readonly WrapPanel Actions = new() { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 18, 0, 0) };

    protected Dialog(Window owner, string title, double width = 520)
    {
        Owner = owner;
        Title = "Input Inspector"; // the big heading inside shows the dialog's own title (no repeated text)
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SizeToContent = SizeToContent.Height;
        Width = width;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        var heading = Ui.Text(title, 22).WithMargin(0, 0, 0, 12);
        var all = Ui.Stack(heading, Body, Actions);
        all.Margin = new Thickness(26, 22, 26, 22);
        Content = new ScrollViewer { Content = all, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MaxHeight = SystemParameters.WorkArea.Height * 0.85 };
    }

    protected Button AddButton(string text, Action onClick, bool primary = false)
    {
        var b = Ui.Button(text, onClick, primary);
        b.Margin = new Thickness(10, 0, 0, 8);
        Actions.Children.Add(b);
        return b;
    }
}

/// <summary>A yes/no question. The safe answer (No) is the Cancel button.</summary>
public sealed class ConfirmDialog : Dialog
{
    private bool _yes;

    private ConfirmDialog(Window owner, string title, string text, string yes, string no) : base(owner, title, 480)
    {
        Body.Children.Add(Ui.Text(text, 14));
        AddButton(no, Close).IsCancel = true;
        AddButton(yes, () => { _yes = true; Close(); }, primary: true).IsDefault = true;
    }

    public static bool Ask(Window owner, string title, string text, string yes, string no)
    {
        var dialog = new ConfirmDialog(owner, title, text, yes, no);
        dialog.ShowDialog();
        return dialog._yes;
    }
}

/// <summary>A short message with an OK button.</summary>
public sealed class MessageDialog : Dialog
{
    public MessageDialog(Window owner, string title, string text) : base(owner, title, 460)
    {
        Body.Children.Add(Ui.Text(text, 14));
        AddButton("OK", Close, primary: true).IsDefault = true;
    }

    public static void Show(Window owner, string title, string text) => new MessageDialog(owner, title, text).ShowDialog();
}

/// <summary>About: version, what the program does and does not do, and the font licenses.</summary>
public sealed class AboutDialog : Dialog
{
    public AboutDialog(Window owner) : base(owner, "About Input Inspector", 560)
    {
        Body.Children.Add(Ui.Text($"Version {AppData.Version}", 15).WithMargin(0, 0, 0, 10));
        Body.Children.Add(Ui.Text("Input Inspector checks your mouse, keyboard, controller and webcam. It reads and tests only: it changes no " +
                                  "settings, installs nothing and needs no admin rights. It starts Offline. It goes online only after you say yes, " +
                                  "and then connects only when you click Send on a bug report or feature request (you see the full text first) or click Check for Updates.", 14).WithMargin(0, 0, 0, 10));
        Body.Children.Add(Ui.WithInfo(Ui.Muted("Fonts: Special Elite (Apache License 2.0) and VT323 (SIL Open Font License 1.1)."),
            "Both fonts come from Google Fonts. The license texts are built into the program."));
        AddButton("Show Font Licenses", ShowLicenses);
        AddButton("OK", Close, primary: true).IsDefault = true;
    }

    private void ShowLicenses()
    {
        var text = AppData.ReadBuiltIn("licenses/SpecialElite-LICENSE.txt") + "\n\n" + AppData.ReadBuiltIn("licenses/VT323-OFL.txt");
        var box = new TextBox { Text = text, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = 260, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Body.Children.Add(box.WithMargin(0, 12, 0, 0));
    }
}

/// <summary>
/// Report a Bug / Request a Feature. The user sees the full text that will be sent (and the log, when the box is
/// ticked) and must click Send. Nothing is sent otherwise.
/// </summary>
public sealed class ReportDialog : Dialog
{
    private readonly string _kind;
    private readonly TextBox _title = new() { MaxLength = Reports.MaxTitle };
    private readonly TextBox _text = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Height = 140, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly CheckBox _attach = new() { Content = "Attach today's log (shown below, sent only if ticked)", Margin = new Thickness(0, 12, 0, 0) };
    private readonly TextBox _log = new() { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = 140, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        Visibility = Visibility.Collapsed, Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBlock _problem = Ui.Text("", 13, "BadBrush");
    private readonly Button _send;

    public ReportDialog(Window owner, string kind) : base(owner, kind == "report" ? "Report a Bug" : "Request a Feature", 560)
    {
        _kind = kind;
        Body.Children.Add(Ui.WithInfo(Ui.Muted(kind == "report" ? "Tell us what went wrong." : "Tell us what you would like."),
            "This text goes to the maker's private inbox. Nothing else is sent: no name, no PC name, no device list."));
        Body.Children.Add(Ui.Muted("Title").WithMargin(0, 14, 0, 4));
        Body.Children.Add(_title);
        Body.Children.Add(Ui.Muted(kind == "report" ? "What happened? What did you expect?" : "What should Input Inspector do?").WithMargin(0, 12, 0, 4));
        Body.Children.Add(_text);
        if (kind == "report")
        {
            Body.Children.Add(_attach);
            Body.Children.Add(_log);
            _attach.Click += (_, _) =>
            {
                _log.Text = _attach.IsChecked == true ? Log.ReadNewest() : "";
                _log.Visibility = _attach.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
            };
        }
        Body.Children.Add(_problem.WithMargin(0, 10, 0, 0));
        AddButton("Cancel", Close).IsCancel = true;
        _send = AddButton("Send", () => _ = SendAsync(), primary: true);
        Loaded += (_, _) => _title.Focus();
    }

    private async Task SendAsync()
    {
        var problem = Reports.Problem(_title.Text, _text.Text);
        if (problem is not null) { _problem.Text = problem; return; }
        _send.IsEnabled = false;
        _problem.Text = "";
        try
        {
            var text = _kind == "report" ? Reports.BugText(_text.Text, _attach.IsChecked == true ? _log.Text : null) : _text.Text;
            await Relay.SendAsync(_kind, _title.Text, text);
            var owner = Owner;
            Close();
            MessageDialog.Show(owner, "Sent", "Thank you. Your message arrived in the inbox.");
        }
        catch (RelayException ex)
        {
            _problem.Text = ex.Message;
            _send.IsEnabled = true;
        }
    }
}

/// <summary>Check for Updates: asks GitHub once, shows the answer, and updates only after "Update Now".</summary>
public sealed class UpdateDialog : Dialog
{
    private readonly TextBlock _text = Ui.Text("Looking for a newer version...", 14);
    private readonly ProgressBar _progress = new() { Height = 6, Maximum = 1, Margin = new Thickness(0, 12, 0, 0), Visibility = Visibility.Collapsed };
    private ReleaseInfo? _release;
    private bool _installing;

    public UpdateDialog(Window owner) : base(owner, "Check for Updates", 480)
    {
        Body.Children.Add(_text);
        Body.Children.Add(_progress);
        Loaded += async (_, _) => await CheckAsync();
        // The window stays open while the new version downloads and swaps in.
        Closing += (_, e) => e.Cancel = _installing;
    }

    private async Task CheckAsync()
    {
        try
        {
            _release = await ProgramUpdate.CheckAsync();
            Actions.Children.Clear();
            if (_release is null || !Updates.IsNewer(_release.Version, AppData.Version))
            {
                _text.Text = $"You have the newest version ({AppData.Version}).";
                AddButton("OK", Close, primary: true).IsDefault = true;
                return;
            }
            _text.Text = $"Version {_release.Version} is ready. You have {AppData.Version}. The update takes about a minute; " +
                         "Input Inspector restarts by itself.";
            AddButton("Later", Close).IsCancel = true;
            AddButton("Update Now", ConfirmInstall, primary: true).IsDefault = true;
        }
        catch (UpdateException ex)
        {
            Actions.Children.Clear();
            _text.Text = ex.Message;
            AddButton("Open Download Page", ProgramUpdate.OpenReleasesPage);
            AddButton("OK", Close, primary: true);
        }
    }

    /// <summary>
    /// The update replaces the program file, and the program cannot put the old file back. So after "Update Now"
    /// a last step says this plainly before anything happens (owner rule: explain a change that cannot be undone).
    /// </summary>
    private void ConfirmInstall()
    {
        Actions.Children.Clear();
        _text.Text = "This cannot be undone from inside Input Inspector: the new version replaces this one. " +
                     "If you want the old version back later, you can download it again from the download page.";
        AddButton("Cancel", Close).IsCancel = true;
        AddButton("Update", () => _ = InstallAsync(), primary: true).IsDefault = true;
    }

    private async Task InstallAsync()
    {
        if (_release is null) return;
        _installing = true;
        Actions.Children.Clear();
        _text.Text = "Downloading...";
        _progress.Visibility = Visibility.Visible;
        try
        {
            await ProgramUpdate.InstallAsync(_release, new Progress<double>(p => _progress.Value = p));
            // Family rule 14: the old version closes by itself as soon as the new one starts.
            Application.Current.Shutdown(0);
        }
        catch (Exception ex)
        {
            _installing = false;
            if (ex is not UpdateException) Log.Warn("update", ex.ToString());
            _progress.Visibility = Visibility.Collapsed;
            _text.Text = ex is UpdateException ? ex.Message : "The update did not work. Your version still works. You can download the new version from the download page.";
            AddButton("Open Download Page", ProgramUpdate.OpenReleasesPage);
            AddButton("OK", Close, primary: true);
        }
    }
}
