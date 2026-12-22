// Starboard, an unofficial telemetry dashboard for Star Citizen (fan tool): a small Windows app that shows the status panel (index.html) on a chosen monitor,
// with no browser. It hosts the page in WebView2 (the web engine built into Windows 10 and 11),
// sits in the system tray, and never takes focus from the game.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;

namespace SpaceSimPit;

public sealed class Settings
{
    public string Monitor { get; set; } = "";          // device name, e.g. \\.\DISPLAY2; empty = first non-primary
    public string Feed { get; set; } = "game";         // "game" (built-in link), "demo", or ws://host:port/pit
    public string PassphraseProtected { get; set; } = "";   // typed in Setup, encrypted for this Windows user; empty = read it from the game
    public bool Actions { get; set; } = true;          // let button presses send game actions
    public bool Lan { get; set; } = false;
    public bool LockPanel { get; set; } = false;
    public string Drawing { get; set; } = "cpu";   // cpu = no graphics card (default: shared still upset NVIDIA Broadcast); shared = CPU paints, card shows; gpu = card does it all
    public string PanelMode { get; set; } = "window";  // window: normal window (resize, minimise, maximise, close) | kiosk: borderless full screen that never takes focus
    public int[]? PanelBounds { get; set; }            // last normal size and place of the panel window
    public bool PanelMaximised { get; set; } = true;
    public bool TrayTipShown { get; set; }      // locked: the panel ignores the mouse completely             // tablet or phone over Wi-Fi
    public string LanPin { get; set; } = "";
    public Dictionary<string, string> Keys { get; set; } = new();   // tap id -> the player's own SC key binding, e.g. "ralt+KeyF"

    public string Passphrase
    {
        get { try { return PassphraseProtected.Length == 0 ? "" : System.Text.Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(Convert.FromBase64String(PassphraseProtected), null, System.Security.Cryptography.DataProtectionScope.CurrentUser)); } catch { return ""; } }
        set { PassphraseProtected = string.IsNullOrEmpty(value) ? "" : Convert.ToBase64String(System.Security.Cryptography.ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(value), null, System.Security.Cryptography.DataProtectionScope.CurrentUser)); }
    }
    public string Style { get; set; } = "holo";
    public string Colour { get; set; } = "";
    public string Size { get; set; } = "m";
    public bool ShowPanelAtStart { get; set; } = true;

    [System.Text.Json.Serialization.JsonIgnore] public static bool FirstRun { get; private set; }
    static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SpaceSimPit");
    static string FilePath => Path.Combine(Dir, "app.json");
    public static Settings Load()
    {
        Settings s = new();
        FirstRun = !File.Exists(FilePath);
        try { if (File.Exists(FilePath)) s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); } catch { }
        if (s.LanPin.Length != 6) s.LanPin = System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 1000000).ToString("D6");
        return s;
    }
    public void Save()
    {
        try { Directory.CreateDirectory(Dir); File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); } catch { }
    }
}

static class Program
{
    const string AppId = "SpaceSimPit.Panel";
    internal static readonly string[] Styles = ["holo", "crt", "mfd", "glass", "industrial", "gantry"];
    internal static readonly string[] StyleNames = ["Holographic", "Amber CRT", "Green MFD", "Glass", "Industrial", "Gantry (rounded elbows)"];
    internal static readonly string[] Colours = ["", "cyan", "amber", "green", "red", "violet", "white", "orange", "yellow", "blue"];
    internal static readonly string[] Sizes = ["s", "m", "l", "xl", "xxl"];
    internal static readonly string[] SizeNames = ["Small", "Medium", "Large", "Extra large", "Huge"];

    [STAThread]
    static void Main(string[] args)
    {
        string cmd = args.FirstOrDefault()?.TrimStart('-', '/').ToLowerInvariant() ?? "";
        using var mutex = new Mutex(true, AppId, out bool first);
        // a restart (graphics card switch) waits for the old copy to close
        if (!first && cmd == "restart") { try { first = mutex.WaitOne(10000); } catch (AbandonedMutexException) { first = true; } cmd = ""; }
        if (!first)
        {
            // already running: pass the request on to it
            try { using var ev = EventWaitHandle.OpenExisting(AppId + "." + (cmd is "edit" or "replay" or "panel" or "setup" ? cmd : "panel")); ev.Set(); } catch { }
            return;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var app = new TrayApp(cmd);
        Application.Run(app);
    }

    internal static string WebDir()
    {
        string exe = AppContext.BaseDirectory;
        foreach (var d in new[] { Path.Combine(exe, "web"), exe, Path.Combine(exe, "..") })
            if (File.Exists(Path.Combine(d, "index.html"))) return Path.GetFullPath(d);
        return Path.Combine(exe, "web");
    }
}

/// Runs in the tray and owns the windows.
sealed class TrayApp : ApplicationContext
{
    readonly Settings S = Settings.Load();
    readonly NotifyIcon tray;
    CoreWebView2Environment? env;
    PageWindow? panel, editor, replay;
    readonly string startCmd;
    readonly System.Windows.Forms.Timer poll = new() { Interval = 300 };
    readonly Dictionary<string, EventWaitHandle> signals = new();
    internal const string Host = "panel.spacesimpit";
    GameLink? link;
    LanServer? lan;
    string lanError = "";
    string? lastFrame;
    readonly HouseData house = new();
    readonly SynchronizationContext ui;

    public TrayApp(string cmd)
    {
        startCmd = cmd;
        ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        var icon = LoadIcon();
        tray = new NotifyIcon { Icon = icon, Text = "Starboard", Visible = true, ContextMenuStrip = new ContextMenuStrip() };
        tray.ContextMenuStrip.Opening += (_, _) => BuildMenu();
        tray.DoubleClick += (_, _) => ShowSetup();
        BuildMenu();
        foreach (var k in new[] { "panel", "edit", "replay", "setup" })
            signals[k] = new EventWaitHandle(false, EventResetMode.AutoReset, "SpaceSimPit.Panel." + k);
        poll.Tick += (_, _) =>
        {
            if (signals["panel"].WaitOne(0)) ShowPanel();
            if (signals["edit"].WaitOne(0)) ShowEditor();
            if (signals["replay"].WaitOne(0)) ShowReplay();
            if (signals["setup"].WaitOne(0)) ShowSetup();
        };
        poll.Start();
        _ = StartAsync();
    }

    // Ctrl+Alt+S opens Settings, Ctrl+Alt+P shows or hides the panel, from anywhere (even in the game)
    HotkeyWindow? hotkeys;
    void RegisterHotkeys()
    {
        hotkeys = new HotkeyWindow();
        hotkeys.Pressed += id => { if (id == 1) ShowSetup(); else if (id == 2) { if (panel != null && !panel.IsDisposed) HidePanel(); else ShowPanel(); } };
        hotkeys.Register(1, 0x0002 | 0x0001, Keys.S);   // MOD_CONTROL | MOD_ALT
        hotkeys.Register(2, 0x0002 | 0x0001, Keys.P);
    }

    static Icon LoadIcon()
    {
        try
        {
            using var s = typeof(TrayApp).Assembly.GetManifestResourceStream("SpaceSimPit.panel.ico");
            if (s != null) return new Icon(s);
        }
        catch { }
        return SystemIcons.Application;
    }

    static async Task<bool> InstallWebView2()
    {
        var file = Path.Combine(Path.GetTempPath(), "MicrosoftEdgeWebview2Setup.exe");
        try
        {
            using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) })
                await File.WriteAllBytesAsync(file, await http.GetByteArrayAsync("https://go.microsoft.com/fwlink/p/?LinkId=2124703"));
            using var p = Process.Start(new ProcessStartInfo(file, "/silent /install") { UseShellExecute = false });
            if (p == null) return false;
            await p.WaitForExitAsync();
            try { return CoreWebView2Environment.GetAvailableBrowserVersionString() != null; } catch { return false; }
        }
        catch { return false; }
        finally { try { File.Delete(file); } catch { } }
    }

    async Task StartAsync()
    {
        try
        {
            var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SpaceSimPit", "webview");
            var opts = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required --disable-features=Translate" + (S.Drawing == "cpu" || Environment.GetCommandLineArgs().Contains("--safe-graphics") ? " --disable-gpu --disable-gpu-compositing" : S.Drawing == "gpu" ? "" : " --disable-gpu-rasterization --disable-accelerated-2d-canvas --disable-accelerated-video-decode"));
            env = await CoreWebView2Environment.CreateAsync(null, data, opts);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            // the portable version (or a PC that had it removed): fetch Microsoft's small installer and run it
            if (MessageBox.Show("This app needs the Microsoft WebView2 Runtime (the web engine it draws the panel with). It normally comes with Windows 10 and 11 but is missing here.\n\nDownload and install it from Microsoft now? It takes a minute.",
                "Starboard", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes && await InstallWebView2())
            {
                tray.ShowBalloonTip(3000, "Starboard", "WebView2 installed. Starting…", ToolTipIcon.Info);
                await StartAsync();
                return;
            }
            if (MessageBox.Show("WebView2 isn't installed. Open Microsoft's download page? Pick the Evergreen Bootstrapper.", "Starboard", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                Process.Start(new ProcessStartInfo("https://developer.microsoft.com/microsoft-edge/webview2/") { UseShellExecute = true });
            ExitThread();
            return;
        }
        if (!File.Exists(Path.Combine(Program.WebDir(), "index.html")))
        {
            MessageBox.Show($"index.html wasn't found next to the app ({Program.WebDir()}). Reinstall, or put the panel files in a 'web' folder beside the .exe.",
                "Starboard", MessageBoxButtons.OK, MessageBoxIcon.Error);
            ExitThread();
            return;
        }
        RegisterHotkeys();
        if (startCmd == "edit") ShowEditor();
        else if (startCmd == "setup") ShowSetup();
        else if (startCmd == "replay") ShowReplay();
        else if (S.ShowPanelAtStart || startCmd == "panel") ShowPanel();
        UpdateLink();
        if (startCmd == "" && Settings.FirstRun) ShowSetup();
        if (startCmd == "" && !S.ShowPanelAtStart)
            tray.ShowBalloonTip(4000, "Starboard", "Running in the tray. Click Settings on the panel, press Ctrl+Alt+S, or right-click this icon.", ToolTipIcon.Info);
    }

    string Url(string extra)
    {
        var q = new List<string>();
        q.Add(S.Feed.StartsWith("ws", StringComparison.OrdinalIgnoreCase) ? "bridge=" + Uri.EscapeDataString(S.Feed) : S.Feed == "game" ? "app" : "demo");
        if (S.LockPanel && extra.Length == 0) q.Add("lock");
        if (S.PanelMode == "kiosk" && extra.Length == 0) q.Add("kiosk");
        if (extra.Length > 0) q.Add(extra);
        return $"https://{Host}/index.html?" + string.Join("&", q);
    }

    Screen PanelScreen()
    {
        var all = Screen.AllScreens;
        return all.FirstOrDefault(s => s.DeviceName == S.Monitor) ?? all.FirstOrDefault(s => !s.Primary) ?? Screen.PrimaryScreen!;
    }

    void ShowPanel()
    {
        if (env == null) return;
        if (panel == null || panel.IsDisposed)
        {
            var kiosk = S.PanelMode == "kiosk";
            panel = new PageWindow(env, Url(""), kiosk ? PageWindow.Kind.Panel : PageWindow.Kind.PanelWindow, "Starboard");
            panel.FormClosing += (_, _) =>
            {
                if (panel == null || panel.Kind_ != PageWindow.Kind.PanelWindow) return;
                var b = panel.RestoreBoundsSafe;
                S.PanelBounds = [b.X, b.Y, b.Width, b.Height]; S.PanelMaximised = panel.WindowState == FormWindowState.Maximized || panel.IsFull;
                if (!S.TrayTipShown) { S.TrayTipShown = true; tray.ShowBalloonTip(5000, "Starboard", "Still running here in the tray. Ctrl+Alt+P brings the panel back, Ctrl+Alt+S opens Settings.", ToolTipIcon.Info); }
                S.Save();
            };
            panel.FormClosed += (_, _) => panel = null;
            panel.Message += OnPageMessage;
        }
        panel.PlaceOn(PanelScreen(), S.PanelBounds, S.PanelMaximised);
        panel.ShowQuiet();
    }
    void HidePanel() { panel?.Close(); panel = null; }
    void ReloadPanel() { if (panel != null) panel.Navigate(Url("")); }
    void RecreatePanel() { if (panel != null) { HidePanel(); ShowPanel(); } }

    void ShowEditor() => ShowConfig("edit");
    void ShowSetup() => ShowConfig("setup");
    // Setup and the layout editor share one window; they always run the demo feed so values move
    void ShowConfig(string mode)
    {
        if (env == null) return;
        var u = $"https://{Host}/index.html?demo&{mode}";
        if (editor == null || editor.IsDisposed)
        {
            editor = new PageWindow(env, u, PageWindow.Kind.Window, "Starboard: settings");
            editor.FormClosed += (_, _) => editor = null;
            editor.Message += OnPageMessage;
        }
        else editor.Navigate(u);
        editor.Show(); editor.WindowState = FormWindowState.Maximized; editor.Activate();
    }

    // messages from the Setup screen
    void OnPageMessage(PageWindow from, JsonElement m)
    {
        string type = m.TryGetProperty("type", out var t) ? t.GetString() ?? "" : "";
        if (type == "close") { from.Close(); return; }
        if (type == "fullscreen") { from.ToggleFull(); return; }
        if (type == "open") { var w = m.TryGetProperty("what", out var x) ? x.GetString() : ""; if (w == "edit") ShowEditor(); else ShowSetup(); return; }
        if (type == "setApp")
        {
            string key = m.GetProperty("key").GetString() ?? "";
            var v = m.GetProperty("value");
            switch (key)
            {
                case "monitor": S.Monitor = v.GetString() ?? ""; S.PanelBounds = null; if (panel != null) panel.PlaceOn(PanelScreen(), null, true); break;
                case "panelMode": S.PanelMode = v.GetString() == "kiosk" ? "kiosk" : "window"; S.Save(); RecreatePanel(); break;
                case "feed": var f = v.GetString() ?? "demo"; S.Feed = f.StartsWith("ws", StringComparison.OrdinalIgnoreCase) ? f : f == "game" ? "game" : "demo"; ReloadPanel(); UpdateLink(); break;
                case "passphrase": S.Passphrase = (v.GetString() ?? "").Trim(); S.Save(); link?.Reset(); break;
                case "actions": S.Actions = v.GetBoolean(); break;
                case "lock": S.LockPanel = v.GetBoolean(); S.Save(); ReloadPanel(); break;
                case "lan": S.Lan = v.GetBoolean(); S.Save(); UpdateLink(); break;
                case "key": if (v.ValueKind == JsonValueKind.Object) { var id = v.GetProperty("id").GetString() ?? ""; var combo = v.GetProperty("combo").GetString() ?? ""; if (id.Length is > 0 and < 40) { if (combo.Length == 0) S.Keys.Remove(id); else S.Keys[id] = combo; } } break;
                case "showAtStart": S.ShowPanelAtStart = v.GetBoolean(); break;
                case "autostart": SetAutostart(v.GetBoolean()); break;
            }
            S.Save();
        }
        if (type is "getApp" or "setApp") from.Post(AppState());
        if (type == "feedHello") { from.Post(new { type = "status", status = link?.Status ?? "off" }); if (lastFrame != null) from.PostJson(lastFrame); if (house.Latest is { } hs) from.PostJson(hs); }
        if (type == "goveeScan") { _ = GoveeLan.Scan().ContinueWith(t => ui.Post(_ => from.Post(new { type = "goveeFound", list = t.IsCompletedSuccessfully ? t.Result.Select(l => new { ip = l.Ip, sku = l.Sku }).ToArray() : Array.Empty<object>() }), null)); return; }
        if (type == "govee" && m.TryGetProperty("state", out var gst))
        {
            var ips = m.TryGetProperty("ips", out var gi) && gi.ValueKind == JsonValueKind.Array ? gi.EnumerateArray().Select(e => e.GetString() ?? "").ToList() : new List<string>();
            var copy = gst.Clone(); _ = Task.Run(() => GoveeLan.Apply(ips, copy)); return;
        }
        if (type is "action" or "key") _ = Act(m).ContinueWith(t => { if (t.Result != null) ui.Post(_ => from.Post(t.Result), null); });
    }

    // a button or tap on the panel or a tablet: one press = one game action or one key press, never anything automatic
    async Task<object?> Act(JsonElement m)
    {
        string type = m.TryGetProperty("type", out var t) ? t.GetString() ?? "" : "";
        if (type == "action")
        {
            var a = m.TryGetProperty("action", out var x) ? x.GetString() ?? "" : "";
            if (!S.Actions) return new { type = "result", action = a, status = "disabled" };
            if (link == null) return new { type = "result", action = a, status = "offline" };
            return new { type = "result", action = a, status = await link.Trigger(a) };
        }
        if (type == "key")
        {
            var id = m.TryGetProperty("id", out var x) ? x.GetString() ?? "" : "";
            if (!S.Actions) return new { type = "result", action = id, status = "disabled" };
            S.Keys.TryGetValue(id, out var combo);
            var r = await Task.Run(() => KeyInput.Press(combo));
            return new { type = "result", action = id, status = r };
        }
        return null;
    }

    // what tablets send: presses, plus house readings from Home Assistant, which go to every panel
    async Task<object?> FromLan(JsonElement m)
    {
        if (!(m.ValueKind == JsonValueKind.Object && m.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String && t.GetString() == "house")) return await Act(m);
        if (house.Take(m) is { } json) { lan?.Broadcast(json); ui.Post(_ => { if (S.Feed == "game") panel?.PostJson(json); }, null); }
        return null;
    }

    // the game link runs while the panel shows live game data or the tablet server is on
    void UpdateLink()
    {
        bool want = S.Feed == "game" || S.Lan;
        if (want && link == null)
        {
            link = new GameLink(() => S.Passphrase);
            link.Frame += json => { lastFrame = json; lan?.Broadcast(json); ui.Post(_ => { if (S.Feed == "game") panel?.PostJson(json); }, null); };
            link.StatusChanged += st =>
            {
                var msg = JsonSerializer.Serialize(new { type = "status", status = st });
                lan?.Broadcast(msg);
                ui.Post(_ => { if (S.Feed == "game") panel?.PostJson(msg); editor?.Post(AppState()); }, null);
            };
        }
        else if (!want && link != null) { link.Dispose(); link = null; lastFrame = null; }
        if (S.Lan && lan == null)
        {
            try
            {
                lanError = "";
                lan = new LanServer(Program.WebDir(), S.LanPin, FromLan,
                    () => new[] { JsonSerializer.Serialize(new { type = "status", status = link?.Status ?? "off" }) }.Concat(lastFrame != null ? [lastFrame] : Array.Empty<string>()).Concat(house.Latest is { } h ? [h] : Array.Empty<string>()));
            }
            catch (Exception e) { lanError = e is System.Net.Sockets.SocketException ? $"Port {LanServer.Port} is in use by something else" : e.Message; lan = null; }
        }
        else if (!S.Lan && lan != null) { lan.Dispose(); lan = null; }
        editor?.Post(AppState());
    }
    object AppState()
    {
        int i = 1;
        var mons = Screen.AllScreens.Select(s => new { id = s.DeviceName, name = $"Screen {i++}: {s.Bounds.Width}×{s.Bounds.Height}{(s.Primary ? " (main screen)" : "")}" }).ToArray();
        return new
        {
            type = "app", monitors = mons, monitor = PanelScreen().DeviceName, feed = S.Feed, showAtStart = S.ShowPanelAtStart, autostart = Autostart(),
            lockPanel = S.LockPanel, panelMode = S.PanelMode, link = link?.Status ?? "off", pass = S.Passphrase.Length > 0 ? "setup" : link?.PassSource ?? "", actions = S.Actions,
            lan = S.Lan && lan != null, lanUrl = lan != null ? LanServer.LanAddress() ?? $"http://<this PC>:{LanServer.Port}/" : "", lanPin = S.LanPin, lanError,
            keys = S.Keys,
        };
    }
    void ShowReplay()
    {
        if (env == null) return;
        if (replay == null || replay.IsDisposed)
        {
            replay = new PageWindow(env, $"https://{Host}/index.html?replay", PageWindow.Kind.Window, "Starboard: replay");
            replay.FormClosed += (_, _) => replay = null;
        }
        replay.Show(); replay.WindowState = FormWindowState.Maximized; replay.Activate();
    }

    void BuildMenu()
    {
        var m = tray.ContextMenuStrip!;
        m.Items.Clear();
        bool showing = panel != null && !panel.IsDisposed;
        m.Items.Add(new ToolStripMenuItem(showing ? "Hide panel" : "Show panel", null, (_, _) => { if (showing) HidePanel(); else ShowPanel(); }) { Font = new Font(m.Font, FontStyle.Bold), ShortcutKeyDisplayString = "Ctrl+Alt+P" });
        m.Items.Add(new ToolStripMenuItem("Settings…", null, (_, _) => ShowSetup()) { ShortcutKeyDisplayString = "Ctrl+Alt+S" });
        m.Items.Add("Edit layout…", null, (_, _) => ShowEditor());
        m.Items.Add("Replay a session…", null, (_, _) => ShowReplay());
        m.Items.Add(new ToolStripSeparator());
        var draw = new ToolStripMenuItem("Drawing (restarts)");
        foreach (var (key, name) in new[] { ("cpu", "CPU only (default)"), ("shared", "Shared: CPU paints, graphics card shows"), ("gpu", "Graphics card only") })
            draw.DropDownItems.Add(new ToolStripMenuItem(name, null, (_, _) =>
            {
                if (S.Drawing == key) return;
                S.Drawing = key; S.Save();
                try { Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, Arguments = "--restart" }); } catch { }
                tray.Visible = false; ExitThread();
            }) { Checked = S.Drawing == key });
        m.Items.Add(draw);
        m.Items.Add("Open the settings folder", null, (_, _) => Process.Start(new ProcessStartInfo(Program.WebDir()) { UseShellExecute = true }));
        m.Items.Add("Exit", null, (_, _) => { tray.Visible = false; ExitThread(); });
    }

    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName = "Starboard";
    static bool Autostart() { using var k = Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue(RunName) != null || k?.GetValue("SpaceSimPit Panel") != null || k?.GetValue("Star Citizen Telemetry App") != null; }
    static void SetAutostart(bool on)
    {
        using var k = Registry.CurrentUser.CreateSubKey(RunKey);
        k.DeleteValue("SpaceSimPit Panel", false); k.DeleteValue("Star Citizen Telemetry App", false);   // the old names
        if (on) k.SetValue(RunName, $"\"{Environment.ProcessPath}\""); else k.DeleteValue(RunName, false);
    }

    protected override void ExitThreadCore()
    {
        poll.Stop();
        hotkeys?.Dispose();
        link?.Dispose(); lan?.Dispose();
        panel?.Close(); editor?.Close(); replay?.Close();
        tray.Visible = false; tray.Dispose();
        base.ExitThreadCore();
    }
}

/// A window holding the page. The panel kind is borderless, full screen on its monitor,
/// out of the taskbar and Alt+Tab, and never activates, so the game keeps focus.
sealed class PageWindow : Form
{
    public enum Kind { Panel, Window, PanelWindow }
    public Kind Kind_ => kind;
    readonly Kind kind;
    readonly WebView2 view = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.Black };
    string url;

    const int WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOOLWINDOW = 0x00000080, WM_MOUSEACTIVATE = 0x21, MA_NOACTIVATE = 3;

    public PageWindow(CoreWebView2Environment env, string url, Kind kind, string title)
    {
        this.kind = kind; this.url = url;
        Text = title; BackColor = Color.Black;
        Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        if (kind == Kind.Panel) { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; }
        else if (kind == Kind.PanelWindow) { StartPosition = FormStartPosition.Manual; MinimumSize = new Size(640, 400); }
        else { StartPosition = FormStartPosition.CenterScreen; Size = new Size(1600, 1000); }
        Controls.Add(view);
        _ = InitAsync(env);
    }

    async Task InitAsync(CoreWebView2Environment env)
    {
        await view.EnsureCoreWebView2Async(env);
        var w = view.CoreWebView2;
        w.SetVirtualHostNameToFolderMapping(TrayApp.Host, Program.WebDir(), CoreWebView2HostResourceAccessKind.Allow);
        w.Settings.AreDefaultContextMenusEnabled = kind != Kind.Panel;
        w.Settings.AreDevToolsEnabled = false;
        w.Settings.IsStatusBarEnabled = false;
        w.Settings.IsZoomControlEnabled = false;
        w.Settings.AreBrowserAcceleratorKeysEnabled = kind != Kind.Panel;
        // links (e.g. help) open in the user's own browser, not in here
        w.NewWindowRequested += (_, e) => { e.Handled = true; try { Process.Start(new ProcessStartInfo(e.Uri) { UseShellExecute = true }); } catch { } };
        // downloads (layout and recording exports) go to the Downloads folder without asking
        w.DownloadStarting += (_, e) => { e.Handled = true; };
        w.WebMessageReceived += (_, e) =>
        {
            // handle it after WebView2's event returns: opening windows or making new WebView2s inside its event can hang the input
            JsonElement el;
            try { using var d = JsonDocument.Parse(e.WebMessageAsJson); el = d.RootElement.Clone(); } catch { return; }
            BeginInvoke(() => { try { Message?.Invoke(this, el); } catch { } });
        };
        w.Navigate(url);
    }

    public event Action<PageWindow, JsonElement>? Message;
    public void Post(object o) => PostJson(JsonSerializer.Serialize(o));
    public void PostJson(string json) { if (IsDisposed) return; try { view.CoreWebView2?.PostWebMessageAsJson(json); } catch { } }

    public void Navigate(string u) { url = u; if (view.CoreWebView2 != null) view.CoreWebView2.Navigate(u); }

    public void PlaceOn(Screen s, int[]? saved = null, bool max = true)
    {
        if (kind == Kind.Panel) { Bounds = s.Bounds; return; }
        if (kind != Kind.PanelWindow) return;
        if (IsFull) ToggleFull();
        WindowState = FormWindowState.Normal;
        var r = saved is { Length: 4 } ? new Rectangle(saved[0], saved[1], saved[2], saved[3]) : Rectangle.Empty;
        // use the saved size only if it is still on that screen
        Bounds = r.Width >= 640 && s.WorkingArea.IntersectsWith(r) ? r : Rectangle.Inflate(s.WorkingArea, -s.WorkingArea.Width / 10, -s.WorkingArea.Height / 10);
        if (max) WindowState = FormWindowState.Maximized;
    }

    // F11 (from the page): borderless full screen and back
    public bool IsFull { get; private set; }
    FormWindowState fullPrevState; Rectangle fullPrevBounds;
    public void ToggleFull()
    {
        if (kind != Kind.PanelWindow) return;
        if (!IsFull)
        {
            fullPrevState = WindowState; fullPrevBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            var scr = Screen.FromControl(this);
            WindowState = FormWindowState.Normal; FormBorderStyle = FormBorderStyle.None; Bounds = scr.Bounds; IsFull = true;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable; Bounds = fullPrevBounds; WindowState = fullPrevState; IsFull = false;
        }
    }
    public Rectangle RestoreBoundsSafe => IsFull ? fullPrevBounds : WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;

    public void ShowQuiet()
    {
        if (!Visible) Show();
        if (kind == Kind.Panel) ShowWindow(Handle, 4 /*SW_SHOWNOACTIVATE*/);
    }

    protected override bool ShowWithoutActivation => kind == Kind.Panel;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            if (kind == Kind.Panel) cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (kind == Kind.Panel && m.Msg == WM_MOUSEACTIVATE) { m.Result = MA_NOACTIVATE; return; }
        base.WndProc(ref m);
    }

    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}

/// a hidden window that receives the global hotkeys
sealed class HotkeyWindow : NativeWindow, IDisposable
{
    readonly List<int> ids = new();
    public event Action<int>? Pressed;
    public HotkeyWindow() { CreateHandle(new CreateParams()); }
    public void Register(int id, uint mods, Keys key) { if (RegisterHotKey(Handle, id, mods | 0x4000 /*NOREPEAT*/, (uint)key)) ids.Add(id); }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312) Pressed?.Invoke(m.WParam.ToInt32());
        base.WndProc(ref m);
    }
    public void Dispose() { foreach (var i in ids) UnregisterHotKey(Handle, i); DestroyHandle(); }
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint mods, uint vk);
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
}
