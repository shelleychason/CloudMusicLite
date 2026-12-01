using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.VisualBasic.ApplicationServices;
using Microsoft.Win32;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

internal sealed class MusicApp : WindowsFormsApplicationBase
{
    internal static void RunPlayer(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        new MusicApp().Run(args);
    }

    private MusicApp()
    {
        IsSingleInstance = true;
    }

    protected override void OnCreateMainForm()
    {
        MainForm = new PlayerWindow();
    }

    protected override void OnStartupNextInstance(StartupNextInstanceEventArgs e)
    {
        ((PlayerWindow)MainForm).RestorePlayer();
        e.BringToForeground = true;
        base.OnStartupNextInstance(e);
    }
}

internal sealed class PlayerWindow : Form
{
    private const string HomeUrl = "https://music.163.com/";
    private const string WindowSettings = @"HKEY_CURRENT_USER\Software\CloudMusicLite";
    private readonly WebView2 view = new WebView2();
    private readonly ToolStripButton back = new ToolStripButton("后退");
    private readonly ToolStripButton reload = new ToolStripButton("刷新");
    private readonly ToolStripButton compact = new ToolStripButton("单曲播放器");
    private readonly ToolStripLabel status = new ToolStripLabel();
    private readonly ContextMenuStrip trayMenu = new ContextMenuStrip();
    private readonly NotifyIcon tray = new NotifyIcon();
    private readonly Timer playbackDelay = new Timer { Interval = 10000 };
    private bool initializing;
    private bool exitFromTray;

    internal PlayerWindow()
    {
        Text = "网易云音乐 · 轻听";
        Icon = new Icon(typeof(PlayerWindow), "CloudMusicLite.ico");
        playbackDelay.Tick += delegate
        {
            playbackDelay.Stop();
            var core = view.CoreWebView2;
            if (core != null && core.IsDocumentPlayingAudio) SetLowMemory(true);
        };
        tray.Icon = Icon;
        tray.Text = "轻听 · 网易云音乐";
        tray.ContextMenuStrip = trayMenu;
        tray.DoubleClick += delegate { RestorePlayer(); };
        trayMenu.Items.Add("打开轻听", null, delegate { RestorePlayer(); });
        trayMenu.Items.Add("退出", null, delegate { exitFromTray = true; Close(); });
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1080, 720);
        MinimumSize = new Size(560, 400);

        var bar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        var home = new ToolStripButton("首页");
        compact.Enabled = false;
        compact.ToolTipText = "打开单曲详情页后，切换到网易云官方嵌入播放器";
        compact.Click += delegate
        {
            string id = CurrentSongId();
            if (id != null)
                view.CoreWebView2.Navigate("https://music.163.com/outchain/player?type=2&id=" + id + "&auto=0&height=66");
        };
        bar.Items.AddRange(new ToolStripItem[] { back, home, reload, compact, new ToolStripSeparator(), status });
        back.Enabled = false;
        back.Click += delegate { if (view.CanGoBack) view.GoBack(); };
        home.Click += delegate { if (view.CoreWebView2 != null) view.CoreWebView2.Navigate(HomeUrl); };
        reload.Click += delegate { if (view.CoreWebView2 == null) OpenPlayer(); else view.Reload(); };
        view.Dock = DockStyle.Fill;
        Controls.Add(view);
        Controls.Add(bar);
        Load += delegate { RestoreWindowSize(); };
        ResizeEnd += delegate { SaveWindowSize(); };
        Shown += delegate { tray.Visible = true; OpenPlayer(); };
    }

    private void RestoreWindowSize()
    {
        try
        {
            string saved = Registry.GetValue(WindowSettings, "WindowSize", null) as string;
            if (saved == null) return;
            string[] dimensions = saved.Split('x');
            int width, height;
            if (dimensions.Length != 2 || !int.TryParse(dimensions[0], out width)
                || !int.TryParse(dimensions[1], out height) || width <= 0 || height <= 0) return;
            Rectangle area = Screen.FromControl(this).WorkingArea;
            Size = new Size(Math.Max(MinimumSize.Width, Math.Min(area.Width, width)),
                            Math.Max(MinimumSize.Height, Math.Min(area.Height, height)));
            CenterToScreen();
        }
        catch (SystemException ex)
        {
            if (!(ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)) throw;
            status.Text = "无法读取上次的窗口大小";
        }
    }

    private void SaveWindowSize()
    {
        if (!Visible || WindowState != FormWindowState.Normal) return;
        try
        {
            Registry.SetValue(WindowSettings, "WindowSize", Width + "x" + Height, RegistryValueKind.String);
        }
        catch (SystemException ex)
        {
            if (!(ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)) throw;
            status.Text = "无法保存窗口大小";
        }
    }

    internal void RestorePlayer()
    {
        if (!Visible)
        {
            Show();
            UpdatePlaybackPolicy();
        }
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
    }

    private void UpdatePlaybackPolicy()
    {
        playbackDelay.Stop();
        SetLowMemory(!Visible);
        var core = view.CoreWebView2;
        if (Visible && core != null && core.IsDocumentPlayingAudio) playbackDelay.Start();
    }

    private void SetLowMemory(bool enabled)
    {
        var core = view.CoreWebView2;
        if (core == null) return;
        try
        {
            var target = enabled ? CoreWebView2MemoryUsageTargetLevel.Low : CoreWebView2MemoryUsageTargetLevel.Normal;
            if (core.MemoryUsageTargetLevel != target) core.MemoryUsageTargetLevel = target;
        }
        catch (NotImplementedException)
        {
            // Older WebView2 runtimes can still play in the tray with their default memory policy.
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.Cancel || exitFromTray || e.CloseReason != CloseReason.UserClosing) return;
        using (var dialog = new Form())
        {
            dialog.Text = "关闭轻听";
            dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
            dialog.StartPosition = FormStartPosition.CenterParent;
            dialog.ShowInTaskbar = dialog.MinimizeBox = dialog.MaximizeBox = false;
            dialog.Icon = Icon;
            dialog.AutoScaleMode = AutoScaleMode.Dpi;
            dialog.AutoSize = true;
            dialog.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            var layout = new TableLayoutPanel { AutoSize = true, Padding = new Padding(16) };
            layout.Controls.Add(new Label { AutoSize = true, Text = "隐藏到系统托盘可以继续播放音乐。", Margin = new Padding(3, 2, 3, 14) }, 0, 0);
            var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            var hide = new Button { AutoSize = true, Text = "隐藏到托盘", DialogResult = DialogResult.Yes };
            var quit = new Button { AutoSize = true, Text = "退出轻听", DialogResult = DialogResult.No };
            var cancel = new Button { AutoSize = true, Text = "取消", DialogResult = DialogResult.Cancel };
            buttons.Controls.AddRange(new Control[] { hide, quit, cancel });
            layout.Controls.Add(buttons, 0, 1);
            dialog.Controls.Add(layout);
            dialog.AcceptButton = hide;
            dialog.CancelButton = cancel;
            DialogResult choice = dialog.ShowDialog(this);
            e.Cancel = choice != DialogResult.No;
            if (choice == DialogResult.Yes)
            {
                Hide();
                UpdatePlaybackPolicy();
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            playbackDelay.Dispose();
            tray.Dispose();
            trayMenu.Dispose();
        }
        base.Dispose(disposing);
    }

    private string CurrentSongId()
    {
        Uri page;
        if (view.CoreWebView2 == null || !Uri.TryCreate(view.CoreWebView2.Source, UriKind.Absolute, out page)
            || page.Host != "music.163.com") return null;
        string route = page.Fragment.StartsWith("#/") ? page.Fragment.Substring(1) : page.PathAndQuery;
        int query = route.IndexOf('?');
        if (query < 0 || route.Substring(0, query).TrimEnd('/') != "/song") return null;
        var match = Regex.Match(route.Substring(query + 1), @"(?:^|&)id=([0-9]+)(?:&|$)");
        return match.Success ? match.Groups[1].Value : null;
    }

    private async void OpenPlayer()
    {
        if (initializing) return;
        initializing = true;
        status.Text = "正在打开网易云音乐…";
        try
        {
            string profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                          "CloudMusicLite", "WebView2");
            status.Text = "正在检查本机登录数据的加密状态…";
            await Task.Run(delegate
            {
                var parent = Directory.CreateDirectory(Path.GetDirectoryName(profile));
                if ((parent.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("应用目录是重定向链接，无法确认加密位置。");
                Directory.CreateDirectory(profile);
                EncryptProfileEntry(profile);
            });
            if (IsDisposed || Disposing) return;
            var environment = await CoreWebView2Environment.CreateAsync(null, profile);
            if (IsDisposed || Disposing) return;
            if (!String.Equals(Path.GetFullPath(environment.UserDataFolder).TrimEnd('\\'), profile,
                               StringComparison.OrdinalIgnoreCase))
                throw new IOException("WebView2 使用了其他数据目录，无法确认登录数据已加密。");
            await view.EnsureCoreWebView2Async(environment);
            if (IsDisposed || Disposing) return;
            var core = view.CoreWebView2;
            UpdatePlaybackPolicy();
            core.IsDocumentPlayingAudioChanged += delegate { UpdatePlaybackPolicy(); };
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.HistoryChanged += delegate { back.Enabled = core.CanGoBack; };
            core.SourceChanged += delegate { compact.Enabled = CurrentSongId() != null; };
            core.NavigationStarting += delegate
            {
                playbackDelay.Stop();
                SetLowMemory(!Visible);
                status.Text = "正在载入…";
            };
            core.NavigationCompleted += delegate(object sender, CoreWebView2NavigationCompletedEventArgs e)
            {
                status.Text = e.IsSuccess ? "" : "载入未完成，可点击刷新重试 · " + e.WebErrorStatus;
                UpdatePlaybackPolicy();
                if (e.IsSuccess) view.Focus();
            };
            core.DocumentTitleChanged += delegate
            {
                Text = String.IsNullOrWhiteSpace(core.DocumentTitle) ? "网易云音乐 · 轻听" : core.DocumentTitle + " · 轻听";
            };
            core.NewWindowRequested += delegate(object sender, CoreWebView2NewWindowRequestedEventArgs e)
            {
                e.Handled = true;
                Uri uri;
                if (Uri.TryCreate(e.Uri, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps)
                    core.Navigate(uri.AbsoluteUri);
            };
            core.Navigate(HomeUrl);
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !Disposing)
                status.Text = "启动失败，可点击刷新重试 · " + ex.Message;
        }
        finally { initializing = false; }
    }

    private static void EncryptProfileEntry(string path)
    {
        var attributes = File.GetAttributes(path);
        if ((attributes & FileAttributes.ReparsePoint) != 0)
            throw new IOException("登录数据目录中存在重定向链接，无法确认加密位置。");
        if ((attributes & FileAttributes.Encrypted) == 0)
        {
            File.Encrypt(path);
            if ((File.GetAttributes(path) & FileAttributes.Encrypted) == 0)
                throw new IOException("Windows 未能加密登录数据，请确认该目录支持 EFS。");
        }
        if ((attributes & FileAttributes.Directory) != 0)
            foreach (string entry in Directory.EnumerateFileSystemEntries(path))
                EncryptProfileEntry(entry);
    }
}
