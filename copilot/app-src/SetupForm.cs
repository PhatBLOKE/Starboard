// One Setup window: Brain (AI box or free API key), Talking, Voice, Game. Changes apply on Save.
namespace SpaceSimPit;

sealed class SetupForm : Form
{
    readonly Copilot app;
    readonly Settings S;
    readonly ToolTip tips = new() { AutoPopDelay = 20000 };

    // brain
    readonly RadioButton rBox = new() { Text = "My own AI box (free, private, no limits)", AutoSize = true };
    readonly RadioButton rApi = new() { Text = "A free API key (nothing to install, daily limits)", AutoSize = true };
    readonly TextBox boxHost = new() { Width = 220, PlaceholderText = "e.g. 192.168.1.50" };
    readonly ComboBox boxModel = new() { Width = 260, DropDownStyle = ComboBoxStyle.DropDown };
    readonly CheckBox boxSpeech = new() { Text = "Hear me on the AI box (frees up this PC)", AutoSize = true };
    readonly CheckBox boxVoice = new() { Text = "Talk with the AI box's Kokoro voices", AutoSize = true };
    readonly CheckBox boxStatus = new() { Text = "Let the AI read my ship status (stays on my network)", AutoSize = true };
    readonly Label boxResult = new() { AutoSize = true, MaximumSize = new Size(560, 0) };
    readonly ComboBox apiProv = new() { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
    readonly TextBox apiKey = new() { Width = 360, UseSystemPasswordChar = true, PlaceholderText = "paste your free key here" };
    readonly ComboBox apiModel = new() { Width = 260, DropDownStyle = ComboBoxStyle.DropDown };
    readonly ComboBox backupProv = new() { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
    readonly TextBox backupKey = new() { Width = 360, UseSystemPasswordChar = true, PlaceholderText = "optional second free key" };
    readonly TextBox customUrl = new() { Width = 360, PlaceholderText = "https://…/v1" };
    readonly Label apiResult = new() { AutoSize = true, MaximumSize = new Size(560, 0) };
    readonly LinkLabel getKey = new() { AutoSize = true, Text = "Get a free key" };

    // talking
    readonly ComboBox mic = new() { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
    readonly ProgressBar meter = new() { Width = 320, Height = 10, Maximum = 100 };
    readonly RadioButton rPtt = new() { Text = "Push to talk: hold a button while you speak", AutoSize = true };
    readonly RadioButton rVoice = new() { Text = "Voice activation: just talk (start with my name)", AutoSize = true };
    readonly Button pttSet = new() { Text = "Set button…", AutoSize = true };
    readonly Label pttLabel = new() { AutoSize = true };
    readonly TextBox name = new() { Width = 160 };
    readonly CheckBox needName = new() { Text = "Only listen when I start with the name", AutoSize = true };
    readonly TrackBar sens = new() { Minimum = 0, Maximum = 100, TickFrequency = 10, Width = 240 };
    readonly ComboBox whisper = new() { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
    readonly Button whisperGet = new() { Text = "Download now", AutoSize = true };
    readonly ProgressBar whisperBar = new() { Width = 320, Height = 10, Maximum = 100 };
    string pttKey;

    // voice
    readonly ComboBox winVoice = new() { Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
    readonly ComboBox kokoro = new() { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
    readonly TrackBar rate = new() { Minimum = -5, Maximum = 5, Width = 200 };
    readonly TrackBar vol = new() { Minimum = 0, Maximum = 100, TickFrequency = 10, Width = 200 };
    readonly CheckBox beeps = new() { Text = "Beep when I start and finish talking", AutoSize = true };
    readonly ComboBox persona = new() { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
    readonly TextBox customPersona = new() { Width = 520, Height = 70, Multiline = true, ScrollBars = ScrollBars.Vertical, PlaceholderText = "Describe the personality in your own words" };

    // game
    readonly TextBox pass = new() { Width = 260, UseSystemPasswordChar = true, PlaceholderText = "leave empty to read it from the game" };
    readonly CheckBox acts = new() { Text = "Let my voice send game actions", AutoSize = true };
    readonly Label linkState = new() { AutoSize = true };

    public SetupForm(Copilot app)
    {
        this.app = app; S = app.S;
        Text = "SC Voice Copilot: Setup";
        Font = new Font("Segoe UI", 10f);
        ClientSize = new Size(680, 640);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Icon = Copilot.AppIcon;

        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 6) };
        tabs.TabPages.Add(BrainPage());
        tabs.TabPages.Add(TalkPage());
        tabs.TabPages.Add(VoicePage());
        tabs.TabPages.Add(GamePage());

        var save = new Button { Text = "Save", AutoSize = true, DialogResult = DialogResult.None };
        var close = new Button { Text = "Close", AutoSize = true };
        var kofi = new LinkLabel { Text = "Free for everyone. If it helps, buy the author a coffee on Ko-fi ♥", AutoSize = true, Margin = new Padding(4, 8, 20, 0) };
        kofi.LinkClicked += (_, _) => Copilot.Open(Program.KofiUrl);
        save.Click += (_, _) => Save();
        close.Click += (_, _) => Close();
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        bottom.Controls.AddRange([close, save, kofi]);
        Controls.Add(tabs);
        Controls.Add(bottom);
        AcceptButton = save;

        LoadValues();
        app.Button.Captured += OnCaptured;
        if (app.Mic != null) app.Mic.Level += OnLevel;
        var t = new System.Windows.Forms.Timer { Interval = 1000 };
        t.Tick += (_, _) => linkState.Text = "Game link: " + app.LinkStatus;
        t.Start();
        FormClosed += (_, _) => { t.Dispose(); app.Button.Captured -= OnCaptured; app.Button.Capturing = false; if (app.Mic != null) app.Mic.Level -= OnLevel; };
        pttKey = S.PttKey;
    }

    void OnLevel(double l) { if (IsHandleCreated) BeginInvoke(() => meter.Value = (int)(l * 100)); }
    void OnCaptured(string b) { BeginInvoke(() => { pttKey = b; pttLabel.Text = TalkButton.Friendly(b); pttSet.Text = "Set button…"; }); }

    // ------------------------------------------------------------------ layout helpers
    static FlowLayoutPanel Page(out TabPage tp, string title)
    {
        tp = new TabPage(title) { Padding = new Padding(12) };
        var f = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        tp.Controls.Add(f);
        return f;
    }
    static Label H(string t) => new() { Text = t, AutoSize = true, Font = new Font("Segoe UI Semibold", 11f), Margin = new Padding(0, 12, 0, 4) };
    static Label P(string t) => new() { Text = t, AutoSize = true, MaximumSize = new Size(600, 0), ForeColor = SystemColors.GrayText, Margin = new Padding(0, 0, 0, 6) };
    static FlowLayoutPanel Row(params Control[] c)
    {
        var r = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0, 2, 0, 2) };
        foreach (var x in c) { x.Margin = new Padding(0, 3, 8, 0); r.Controls.Add(x); }
        return r;
    }
    static Label L(string t) => new() { Text = t, AutoSize = true, Margin = new Padding(0, 6, 6, 0) };

    TabPage BrainPage()
    {
        var f = Page(out var tp, "Brain");
        f.Controls.Add(P("Pick where the AI's thinking happens. Both are free. You can change this any time."));
        f.Controls.Add(rBox);
        f.Controls.Add(P("Runs on a spare Linux PC on your network (for example one with a GTX 1080). Install it there with install-aibox.sh from the AI box folder. Nothing leaves your house."));
        var test = new Button { Text = "Test", AutoSize = true };
        f.Controls.Add(Row(L("AI box address"), boxHost, test));
        f.Controls.Add(Row(L("Model"), boxModel));
        f.Controls.Add(boxSpeech); f.Controls.Add(boxVoice); f.Controls.Add(boxStatus);
        f.Controls.Add(boxResult);
        test.Click += async (_, _) => await TestBox();

        f.Controls.Add(rApi);
        f.Controls.Add(P("Uses a free tier from an AI company. Your words go to them, but your ship status never does. Free tiers have daily limits that can change; instant commands don't use any."));
        foreach (var p in Settings.Providers) { apiProv.Items.Add(p.Value.Name); backupProv.Items.Add(p.Value.Name); }
        backupProv.Items.Insert(0, "(none)");
        var testApi = new Button { Text = "Test", AutoSize = true };
        f.Controls.Add(Row(L("Service"), apiProv, getKey));
        f.Controls.Add(Row(L("Key"), apiKey, testApi));
        f.Controls.Add(Row(L("Address"), customUrl));
        f.Controls.Add(Row(L("Model"), apiModel));
        f.Controls.Add(Row(L("Backup service"), backupProv));
        f.Controls.Add(Row(L("Backup key"), backupKey));
        f.Controls.Add(apiResult);
        getKey.LinkClicked += (_, _) => { var k = ProvKey(apiProv.SelectedIndex); var url = Settings.Providers[k].KeyPage; if (url.Length > 0) Copilot.Open(url); };
        apiProv.SelectedIndexChanged += (_, _) => customUrl.Enabled = ProvKey(apiProv.SelectedIndex) == "custom";
        testApi.Click += async (_, _) => await TestApi();
        rBox.CheckedChanged += (_, _) => Enable();
        rApi.CheckedChanged += (_, _) => Enable();
        return tp;
    }

    static string ProvKey(int i) => i < 0 ? "gemini" : Settings.Providers.Keys.ElementAt(i);

    void Enable()
    {
        foreach (var c in new Control[] { boxHost, boxModel, boxSpeech, boxVoice, boxStatus }) c.Enabled = rBox.Checked;
        foreach (var c in new Control[] { apiProv, apiKey, apiModel, backupProv, backupKey }) c.Enabled = rApi.Checked;
        customUrl.Enabled = rApi.Checked && ProvKey(apiProv.SelectedIndex) == "custom";
    }

    async Task TestBox()
    {
        boxResult.Text = "Testing…";
        var host = boxHost.Text.Trim();
        var parts = new List<string>();
        try
        {
            var models = await Brain.Models($"http://{host}:11434/v1", "", CancellationToken.None);
            boxModel.Items.Clear(); boxModel.Items.AddRange([.. models]);
            parts.Add(models.Count > 0 ? $"Brain OK: {models.Count} model(s), best is {Brain.Pick(models, ["qwen", "llama", "gemma", "granite"])}." : "Brain is running but has no models. Run the install script again.");
        }
        catch (Exception e) { parts.Add("Brain not reachable on port 11434: " + e.Message); }
        try { await Brain.Models($"http://{host}:8000/v1", "", CancellationToken.None); parts.Add("Speech and voices OK."); }
        catch (Exception e) { parts.Add("Speech/voices not reachable on port 8000: " + e.Message); }
        boxResult.Text = string.Join(" ", parts);
    }

    async Task TestApi()
    {
        apiResult.Text = "Testing…";
        var k = ProvKey(apiProv.SelectedIndex);
        var url = k == "custom" ? customUrl.Text.Trim() : Settings.Providers[k].BaseUrl;
        try
        {
            var models = await Brain.Models(url, apiKey.Text.Trim(), CancellationToken.None);
            apiModel.Items.Clear(); apiModel.Items.Add("(pick automatically)"); apiModel.Items.AddRange([.. models]);
            apiResult.Text = $"Key works. {models.Count} models; automatic choice: {Brain.Pick(models, Settings.Providers[k].Prefer)}.";
        }
        catch (Exception e) { apiResult.Text = "That didn't work: " + e.Message; }
    }

    TabPage TalkPage()
    {
        var f = Page(out var tp, "Talking");
        f.Controls.Add(H("Microphone"));
        mic.Items.AddRange([.. AudioIn.Devices()]);
        f.Controls.Add(mic); f.Controls.Add(meter);
        f.Controls.Add(H("How you talk to it"));
        f.Controls.Add(rPtt);
        f.Controls.Add(Row(pttSet, pttLabel));
        f.Controls.Add(P("Any key, a mouse side button, or a joystick/HOTAS button. The game still gets the press too, so pick one that does nothing in Star Citizen."));
        pttSet.Click += (_, _) => { app.Button.Capturing = true; pttSet.Text = "Press it now…"; };
        f.Controls.Add(rVoice);
        f.Controls.Add(Row(L("Its name"), name));
        f.Controls.Add(needName);
        f.Controls.Add(Row(L("Sensitivity"), sens));
        f.Controls.Add(P("Voice activation works best with a headset. With speakers, keep 'start with the name' on so it doesn't react to the game or your mates on comms."));
        f.Controls.Add(H("Hearing on this PC"));
        whisper.Items.AddRange(["Fast (base.en, 148 MB)", "More accurate (small.en, 488 MB, slower)"]);
        f.Controls.Add(Row(whisper, whisperGet)); f.Controls.Add(whisperBar);
        f.Controls.Add(P("Used unless the AI box does the hearing. Runs on the CPU and downloads once."));
        whisperGet.Click += async (_, _) =>
        {
            var m = whisper.SelectedIndex == 1 ? "small.en" : "base.en";
            whisperGet.Enabled = false;
            try { await LocalHearing.Download(m, new Progress<double>(p => whisperBar.Value = (int)(p * 100)), CancellationToken.None); whisperBar.Value = 100; whisperGet.Text = "Downloaded"; }
            catch (Exception e) { MessageBox.Show("Download failed: " + e.Message); whisperGet.Enabled = true; }
        };
        return tp;
    }

    TabPage VoicePage()
    {
        var f = Page(out var tp, "Voice");
        f.Controls.Add(H("Personality"));
        foreach (var p in Brain.Personas) persona.Items.Add(p.Value.Label);
        f.Controls.Add(persona); f.Controls.Add(customPersona);
        persona.SelectedIndexChanged += (_, _) => customPersona.Visible = Brain.Personas.Keys.ElementAt(Math.Max(0, persona.SelectedIndex)) == "custom";
        f.Controls.Add(H("Windows voice"));
        var voices = Voice.WindowsVoices();
        winVoice.Items.Add("(Windows default)"); winVoice.Items.AddRange([.. voices]);
        f.Controls.Add(winVoice);
        f.Controls.Add(P("More voices: Windows Settings > Time & language > Speech > Add voices (English UK has several)."));
        f.Controls.Add(H("AI box voice (Kokoro)"));
        kokoro.Items.AddRange(Voice.KokoroVoices);
        f.Controls.Add(kokoro);
        f.Controls.Add(P("bm_ = British man, bf_ = British woman, am_/af_ = American. Only used when the AI box does the talking."));
        f.Controls.Add(Row(L("Speed"), rate));
        f.Controls.Add(Row(L("Volume"), vol));
        f.Controls.Add(beeps);
        var test = new Button { Text = "Test voice", AutoSize = true };
        test.Click += async (_, _) => { Save(); await app.Voice.Say("Copilot online. All systems nominal, which is more than can be said for your landing."); };
        f.Controls.Add(test);
        return tp;
    }

    TabPage GamePage()
    {
        var f = Page(out var tp, "Game");
        f.Controls.Add(H("Connecting to Star Citizen"));
        f.Controls.Add(P("In Star Citizen: Options > Comms > Game Telemetry, switch it on. For voice actions, also switch on telemetry actions there. The copilot finds the passphrase by itself; only type it here if it can't."));
        f.Controls.Add(Row(L("Passphrase"), pass));
        f.Controls.Add(acts);
        f.Controls.Add(linkState);
        f.Controls.Add(H("What it will and won't do"));
        f.Controls.Add(P("It only does what you ask, when you ask: it never acts on its own because of something in the game. Eject, self destruct and jettisoning cargo need you to say \"confirm\" straight after. " +
                         "Things the game's official action list doesn't cover (shield faces, countermeasures) press your own key bindings, which you set in the instant commands file, and only while Star Citizen is the window in front."));
        var edit = new Button { Text = "Edit instant commands", AutoSize = true };
        edit.Click += (_, _) => Copilot.Open("notepad.exe", Commands.FilePath);
        f.Controls.Add(edit);
        return tp;
    }

    // ------------------------------------------------------------------ values
    void LoadValues()
    {
        rBox.Checked = S.Route == "box"; rApi.Checked = S.Route != "box";
        boxHost.Text = S.BoxHost; boxModel.Text = S.BoxModel;
        boxSpeech.Checked = S.BoxUsesSpeech; boxVoice.Checked = S.BoxUsesVoice; boxStatus.Checked = S.ShareShipStatus;
        apiProv.SelectedIndex = Math.Max(0, Settings.Providers.Keys.ToList().IndexOf(S.ApiProvider));
        apiKey.Text = S.ApiKey; apiModel.Text = S.ApiModel.Length > 0 ? S.ApiModel : "(pick automatically)";
        backupProv.SelectedIndex = S.ApiBackupProvider.Length == 0 ? 0 : 1 + Math.Max(0, Settings.Providers.Keys.ToList().IndexOf(S.ApiBackupProvider));
        backupKey.Text = S.ApiBackupKey; customUrl.Text = S.CustomBaseUrl;
        if (mic.Items.Count > 0) mic.SelectedIndex = Math.Clamp(S.MicDevice, 0, mic.Items.Count - 1);
        rPtt.Checked = S.TalkMode != "voice"; rVoice.Checked = S.TalkMode == "voice";
        pttLabel.Text = TalkButton.Friendly(S.PttKey);
        name.Text = S.Name; needName.Checked = S.NeedName; sens.Value = Math.Clamp(S.VoiceSensitivity, 0, 100);
        whisper.SelectedIndex = S.LocalWhisperModel == "small.en" ? 1 : 0;
        winVoice.SelectedIndex = Math.Max(0, winVoice.Items.IndexOf(S.WindowsVoice));
        kokoro.SelectedIndex = Math.Max(0, Array.IndexOf(Voice.KokoroVoices, S.BoxVoice));
        rate.Value = Math.Clamp(S.VoiceRate, -5, 5); vol.Value = Math.Clamp(S.VoiceVolume, 0, 100); beeps.Checked = S.Beeps;
        persona.SelectedIndex = Math.Max(0, Brain.Personas.Keys.ToList().IndexOf(S.Persona));
        customPersona.Text = S.CustomPersona; customPersona.Visible = S.Persona == "custom";
        pass.Text = S.Passphrase; acts.Checked = S.GameActions;
        Enable();
    }

    void Save()
    {
        if (rBox.Checked && boxHost.Text.Trim().Length == 0) { MessageBox.Show("Type your AI box's address first (its IP address or name on your network)."); return; }
        if (rApi.Checked && ProvKey(apiProv.SelectedIndex) != "custom" && apiKey.Text.Trim().Length == 0) { MessageBox.Show("Paste your free key first. 'Get a free key' opens the page where you make one."); return; }
        S.Route = rBox.Checked ? "box" : "api";
        S.BoxHost = boxHost.Text.Trim(); S.BoxModel = boxModel.Text.Trim();
        S.BoxUsesSpeech = boxSpeech.Checked; S.BoxUsesVoice = boxVoice.Checked; S.ShareShipStatus = boxStatus.Checked;
        S.ApiProvider = ProvKey(apiProv.SelectedIndex); S.ApiKey = apiKey.Text.Trim();
        S.ApiModel = apiModel.Text.StartsWith('(') ? "" : apiModel.Text.Trim();
        S.ApiBackupProvider = backupProv.SelectedIndex <= 0 ? "" : ProvKey(backupProv.SelectedIndex - 1);
        S.ApiBackupKey = backupKey.Text.Trim(); S.CustomBaseUrl = customUrl.Text.Trim();
        S.MicDevice = Math.Max(0, mic.SelectedIndex);
        S.TalkMode = rVoice.Checked ? "voice" : "ptt"; S.PttKey = pttKey;
        S.Name = name.Text.Trim().Length > 0 ? name.Text.Trim() : "Copilot"; S.NeedName = needName.Checked; S.VoiceSensitivity = sens.Value;
        S.LocalWhisperModel = whisper.SelectedIndex == 1 ? "small.en" : "base.en";
        S.WindowsVoice = winVoice.SelectedIndex <= 0 ? "" : winVoice.Text;
        S.BoxVoice = kokoro.Text; S.VoiceRate = rate.Value; S.VoiceVolume = vol.Value; S.Beeps = beeps.Checked;
        S.Persona = Brain.Personas.Keys.ElementAt(Math.Max(0, persona.SelectedIndex)); S.CustomPersona = customPersona.Text;
        S.Passphrase = pass.Text.Trim(); S.GameActions = acts.Checked;
        S.Save();
        if (app.Mic != null) app.Mic.Level -= OnLevel;
        app.Apply();
        if (app.Mic != null) app.Mic.Level += OnLevel;
        app.Say("Settings saved. " + app.RouteText());
        Text = "SC Voice Copilot: Setup (saved)";
    }
}
