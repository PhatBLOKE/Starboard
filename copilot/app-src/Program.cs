// SC Voice Copilot: a free, unofficial voice copilot for Star Citizen.
// Lives in the system tray. Hear -> instant command / status answer / AI -> speak, and act only when the player asks.
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace SpaceSimPit;

static class Program
{
    public const string KofiUrl = "https://ko-fi.com/phatbloke";   // set to the author's Ko-fi page before release
    public const string SupportUrl = "https://ko-fi.com/phatbloke"; // support and privacy contact (CIG's developer terms ask for one)

    [STAThread]
    static void Main()
    {
        using var single = new Mutex(true, "SCVoiceCopilot.single", out bool first);
        if (!first) { MessageBox.Show("SC Voice Copilot is already running. Look for its icon by the clock.", "SC Voice Copilot"); return; }
        ApplicationConfiguration.Initialize();
        // install the UI thread's context first, so background threads (hooks, audio, game link) can hand work back to it
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        Application.Run(new Copilot());
    }
}

sealed class Copilot : ApplicationContext
{
    public Settings S = Settings.Load();
    readonly NotifyIcon tray;
    readonly SynchronizationContext ui;
    public readonly TalkButton Button = new();
    public AudioIn? Mic;
    IHearing? hearing;
    public readonly Voice Voice = new();
    readonly Brain brain = new();
    GameLink? link;
    volatile string lastFrame = "";
    readonly string[] actions;
    (string Action, DateTime At)? pendingDanger;
    readonly CancellationTokenSource quit = new();
    readonly SemaphoreSlim turnGate = new(1, 1);
    public readonly List<string> Log = [];
    public event Action<string>? Logged;
    SetupForm? setup;
    LogForm? logForm;

    public Copilot()
    {
        ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        actions = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "defaults", "actions.txt")).Select(a => a.Trim()).Where(a => a.Length > 0).ToArray();

        tray = new NotifyIcon { Icon = AppIcon, Text = "SC Voice Copilot", Visible = true, ContextMenuStrip = Menu() };
        tray.DoubleClick += (_, _) => ShowSetup();
        Button.Changed += d => { if (d && S.Beeps && S.TalkMode == "ptt") Voice.Beep("on"); Mic?.Ptt(d); };
        Voice.Speaking += on => { if (Mic != null) Mic.Muted = on; };

        Say(Commands.Load());
        Apply();
        if (S.Route == "") ShowSetup();
        else Say("Ready. " + RouteText());
    }

    public static readonly Icon AppIcon = LoadIcon();
    static Icon LoadIcon()
    {
        try
        {
            using var s = typeof(Copilot).Assembly.GetManifestResourceStream("SpaceSimPit.copilot.ico");
            if (s != null) return new Icon(s);
        }
        catch { }
        return SystemIcons.Application;
    }

    ContextMenuStrip Menu()
    {
        var m = new ContextMenuStrip();
        m.Items.Add("Setup…", null, (_, _) => ShowSetup());
        m.Items.Add("Talk log…", null, (_, _) => ShowLog());
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add("Edit instant commands", null, (_, _) => Open("notepad.exe", Commands.FilePath));
        m.Items.Add("Reload instant commands", null, (_, _) => Say(Commands.Load()));
        m.Items.Add("Forget the conversation", null, (_, _) => { brain.Forget(); Say("Conversation forgotten."); });
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add("Read me", null, (_, _) => Open(Path.Combine(AppContext.BaseDirectory, "README.html")));
        m.Items.Add("Support this on Ko-fi ♥", null, (_, _) => Open(Program.KofiUrl));
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add("Exit", null, (_, _) => ExitThread());
        return m;
    }

    public static void Open(string what, string? arg = null)
    {
        try { Process.Start(new ProcessStartInfo(what) { UseShellExecute = true, Arguments = arg == null ? "" : $"\"{arg}\"" }); } catch { }
    }

    public string RouteText() => S.Route switch
    {
        "box" => $"Brain on your AI box at {S.BoxHost}.",
        "api" => $"Brain on {Settings.Providers.GetValueOrDefault(S.ApiProvider).Name ?? S.ApiProvider}.",
        _ => "Not set up yet.",
    };

    /// (re)builds everything from the settings
    public void Apply()
    {
        Button.Bind(S.TalkMode == "ptt" ? S.PttKey : "");
        try
        {
            Mic?.Dispose();
            Mic = new AudioIn(S.MicDevice) { Mode = S.TalkMode, Sensitivity = S.VoiceSensitivity };
            Mic.Clip += pcm => _ = Task.Run(() => Turn(pcm));   // never on the audio or UI thread
            Mic.ListeningChanged += on => Post(() => tray.Text = on ? "SC Voice Copilot: listening…" : "SC Voice Copilot");
        }
        catch (Exception e) { Mic = null; Say("No microphone: " + e.Message); }

        hearing?.Dispose();
        hearing = S.Route == "box" && S.BoxUsesSpeech && S.BoxHost.Length > 0
            ? new RemoteHearing(S.BoxBase(8000), S.BoxSttModel, "")
            : new LocalHearing(S.LocalWhisperModel);

        Voice.Engine = S.Route == "box" && S.BoxUsesVoice && S.BoxHost.Length > 0 ? "box" : "windows";
        Voice.BoxBase = S.BoxHost.Length > 0 ? S.BoxBase(8000) : "";
        Voice.BoxVoice = S.BoxVoice;
        Voice.WindowsVoice = S.WindowsVoice;
        Voice.Rate = S.VoiceRate;
        Voice.Volume = S.VoiceVolume / 100f;

        brain.Name = S.Name.Trim().Length > 0 ? S.Name.Trim() : "Copilot";
        brain.Persona = S.Persona;
        brain.CustomPersona = S.CustomPersona;
        // ship status never goes to a cloud service: only to the player's own AI box, and only if they allow it
        brain.CanReadStatus = S.Route == "box" && S.ShareShipStatus;
        brain.ReadStatus = () => Commands.Summary(State());
        brain.DoAction = DoAction;
        brain.DoKeys = DoKeys;
        brain.Endpoints = Endpoints();

        link?.Dispose();
        link = new GameLink(() => S.Passphrase);
        link.Frame += f => lastFrame = f;
        link.StatusChanged += st => Say("Game link: " + st);
    }

    List<Endpoint> Endpoints()
    {
        var l = new List<Endpoint>();
        if (S.Route == "box" && S.BoxHost.Length > 0)
            l.Add(new Endpoint("your AI box", S.BoxBase(11434), "", S.BoxModel, "none"));
        if (S.Route == "api")
        {
            void Add(string prov, string key, string model)
            {
                if (prov.Length == 0 || (prov != "custom" && key.Length == 0)) return;
                var p = Settings.Providers[prov];
                var url = prov == "custom" ? S.CustomBaseUrl : p.BaseUrl;
                var mdl = model.Length > 0 ? model : prov == "custom" ? S.CustomModel : "";
                if (url.Length > 0) l.Add(new Endpoint(p.Name, url, key, mdl, prov == "gemini" ? "low" : prov == "groq" ? "low" : ""));
            }
            Add(S.ApiProvider, S.ApiKey, S.ApiModel);
            if (S.ApiBackupProvider != S.ApiProvider) Add(S.ApiBackupProvider, S.ApiBackupKey, "");
        }
        return l;
    }

    /// fills in "pick automatically" models by asking each service what it has
    async Task EnsureModels()
    {
        for (int i = 0; i < brain.Endpoints.Count; i++)
        {
            var ep = brain.Endpoints[i];
            if (ep.Model.Length > 0) continue;
            try
            {
                var models = await Brain.Models(ep.BaseUrl, ep.Key, quit.Token);
                var prefer = S.Route == "box" ? new[] { "qwen", "llama", "gemma", "granite", "mistral" }
                           : Settings.Providers.FirstOrDefault(p => p.Value.BaseUrl == ep.BaseUrl).Value.Prefer ?? [];
                brain.Endpoints[i] = ep with { Model = Brain.Pick(models, prefer) };
                Say($"Using {brain.Endpoints[i].Model} on {ep.Label}.");
            }
            catch (Exception e) { Say($"Couldn't list models on {ep.Label}: {e.Message}"); }
        }
    }

    JsonNode? State() { var f = lastFrame; if (f.Length == 0) return null; try { return JsonNode.Parse(f)?["data"]; } catch { return null; } }

    // ------------------------------------------------------------------ one spoken turn
    async Task Turn(byte[] pcm)
    {
        if (!await turnGate.WaitAsync(0)) return;   // still busy with the last one: ignore, rather than queue stale orders
        try
        {
            if (hearing == null) return;
            string said;
            try { said = await hearing.Transcribe(pcm, quit.Token); }
            catch (Exception e) { Say("Hearing failed: " + e.Message); if (S.Beeps) Voice.Beep("err"); return; }
            if (said.Length == 0) return;

            if (S.TalkMode == "voice" && S.NeedName)
            {
                var stripped = StripName(said);
                if (stripped == null) { Say($"(heard, not for me) {said}"); return; }
                said = stripped;
                if (said.Length == 0) { if (S.Beeps) Voice.Beep("on"); return; }
            }
            Say("You: " + said);
            var reply = await Handle(said);
            if (reply == null) { if (S.Beeps) Voice.Beep("off"); return; }
            Say($"{brain.Name}: {reply}");
            await Voice.Say(reply);
        }
        finally { turnGate.Release(); }
    }

    /// voice mode: "Copilot, gear down" -> "gear down"; not addressed to us -> null
    string? StripName(string said)
    {
        var name = Commands.Norm(S.Name).Replace(" ", "");
        if (name.Length == 0) return said;
        var words = System.Text.RegularExpressions.Regex.Matches(said, @"[\p{L}\p{N}']+").ToList();
        int i = words.Count > 0 && words[0].Value.ToLowerInvariant() is "hey" or "ok" or "okay" or "oi" ? 1 : 0;
        // the name may come out as one word or two ("co pilot"): try both
        for (int k = 1; k <= 2 && i + k <= words.Count; k++)
        {
            var head = string.Concat(words.Skip(i).Take(k).Select(w => w.Value.ToLowerInvariant()));
            if (head != name) continue;
            return i + k == words.Count ? "" : said[words[i + k].Index..].Trim();
        }
        return null;
    }

    async Task<string?> Handle(string said)
    {
        var n = Commands.Norm(said);

        // a dangerous action waits for "confirm"
        if (pendingDanger is { } pd)
        {
            pendingDanger = null;
            if (n is "confirm" or "confirmed" or "yes confirm" or "confirm confirm" or "do it" && DateTime.UtcNow - pd.At < TimeSpan.FromSeconds(8))
                return Words(await Trigger(pd.Action), "Confirmed.");
            if (n is "cancel" or "abort" or "no") return "Cancelled.";
        }

        if (n is "stop" or "shut up" or "quiet" or "silence" or "be quiet") { Voice.Stop(); return null; }
        if (n is "forget that" or "new conversation" or "forget everything") { brain.Forget(); return "Forgotten."; }

        var cmd = Commands.Match(said);
        if (cmd != null)
        {
            if (cmd.Action != null && Commands.Dangerous.Contains(cmd.Action))
            {
                pendingDanger = (cmd.Action, DateTime.UtcNow);
                return cmd.Reply ?? "Say confirm.";
            }
            if (cmd.Action != null) return Words(await Trigger(cmd.Action), cmd.Reply);
            if (cmd.Keys != null) return Words(KeyInput.Press(cmd.Keys), cmd.Reply);
            return "That command has no key set yet. Put your Star Citizen key binding in the instant commands file.";
        }

        var status = Commands.Status(said, State());
        if (status != null) return status;

        await EnsureModels();
        try { return await brain.Ask(said, actions.Where(a => !Commands.Dangerous.Contains(a)), KeyCommands(), quit.Token); }
        catch (OperationCanceledException) { return null; }
    }

    IEnumerable<string> KeyCommands() => Commands.List.Where(c => c.Keys != null && c.Action == null).Select(c => c.Say[0]);

    async Task<string> DoAction(string action)
    {
        if (Commands.Dangerous.Contains(action)) return "refused: the player must say that one themselves and confirm it";
        if (!actions.Contains(action)) return "unknown_action";
        return await Trigger(action);
    }

    string DoKeys(string command)
    {
        var c = Commands.List.FirstOrDefault(x => x.Keys != null && x.Say[0] == Commands.Norm(command));
        return c == null ? "unknown command" : KeyInput.Press(c.Keys);
    }

    async Task<string> Trigger(string action)
    {
        if (!S.GameActions) return "disabled";
        if (link == null) return "offline";
        var r = await link.Trigger(action);
        Say($"[action {action}: {r}]");
        return r;
    }

    /// game result -> something to say; null means "just beep"
    static string? Words(string result, string? reply) => result switch
    {
        "ok" => reply,
        "offline" => "I can't reach the game. Is Game Telemetry switched on?",
        "disabled" => "The game isn't accepting actions. Switch on telemetry actions in the game's settings.",
        "map_inactive" or "filtered" => "Can't do that right now.",
        "rate_limited" => "Too quick. Say it again.",
        "not_focused" => "Star Citizen needs to be the window in front for that one.",
        "no_key" or "bad_key" => "That command's key isn't set up properly.",
        _ => "That didn't work.",
    };

    // ------------------------------------------------------------------ windows
    public void Say(string line)
    {
        var l = $"{DateTime.Now:HH:mm:ss}  {line}";
        lock (Log) { Log.Add(l); if (Log.Count > 500) Log.RemoveAt(0); }
        Post(() => Logged?.Invoke(l));
    }

    void Post(Action a) => ui.Post(_ => a(), null);

    public void ShowSetup()
    {
        if (setup == null || setup.IsDisposed) setup = new SetupForm(this);
        setup.Show(); setup.Activate();
    }

    void ShowLog()
    {
        if (logForm == null || logForm.IsDisposed) logForm = new LogForm(this);
        logForm.Show(); logForm.Activate();
    }

    public string LinkStatus => link?.Status ?? "off";

    protected override void ExitThreadCore()
    {
        quit.Cancel();
        tray.Visible = false;
        link?.Dispose(); Mic?.Dispose(); hearing?.Dispose(); Voice.Dispose(); Button.Dispose();
        base.ExitThreadCore();
    }
}
