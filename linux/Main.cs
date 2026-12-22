// Starboard for Linux: reads Star Citizen's Game Telemetry (running under Wine or Proton on this PC)
// and serves the panel to any browser: this computer at http://localhost:8790/ with no code needed,
// and tablets or phones on the home network with the 6-digit code it prints.
//   starboard                 run (Ctrl+C stops)
//   starboard --setup         set the passphrase, the tap keys and the port (asks in the terminal)
// Settings: ~/.config/spacesimpit/link.json (readable by you only). Env: SC_ROOT = the game folder, if not found.
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SpaceSimPit;

sealed class LinkSettings
{
    public int Port { get; set; } = LanServer.Port;
    public string Pin { get; set; } = "";
    public string Passphrase { get; set; } = "";       // empty = read it from the game profile
    public bool Actions { get; set; } = true;
    public Dictionary<string, string> Keys { get; set; } = new();

    public static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "spacesimpit");
    static string FilePath => Path.Combine(Dir, "link.json");
    public static LinkSettings Load()
    {
        LinkSettings s = new();
        try { if (File.Exists(FilePath)) s = JsonSerializer.Deserialize<LinkSettings>(File.ReadAllText(FilePath)) ?? new(); } catch { }
        if (s.Pin.Length != 6) { s.Pin = System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 1000000).ToString("D6"); s.Save(); }
        return s;
    }
    public void Save()
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(FilePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
}

static class Program
{
    static readonly string[] KeyIds = ["shield_f", "shield_a", "shield_l", "shield_r", "shield_reset", "power_wpn", "power_eng", "power_shd", "power_reset"];

    static async Task<int> Main(string[] args)
    {
        var S = LinkSettings.Load();
        if (args.Contains("--selftest")) return SelfTest();
        if (args.Contains("--setup")) { Setup(S); return 0; }
        if (args.Contains("--help") || args.Contains("-h"))
        {
            Console.WriteLine("starboard [--setup]   Star Citizen telemetry -> status panel in your browser. Settings: " + LinkSettings.Dir);
            return 0;
        }

        var web = FindWeb();
        if (web == null) { Console.Error.WriteLine("index.html not found: keep the 'web' folder next to starboard."); return 1; }

        string? lastFrame = null;
        var house = new HouseData();
        LanServer? lan = null;
        var link = new GameLink(() => S.Passphrase);
        link.Frame += j => { lastFrame = j; lan?.Broadcast(j); };
        link.StatusChanged += st =>
        {
            Console.WriteLine($"{DateTime.Now:HH:mm:ss}  game link: {st}" + (st == "no passphrase" ? "  (turn on Game Telemetry in Options > Comms, or run --setup)" : ""));
            lan?.Broadcast(JsonSerializer.Serialize(new { type = "status", status = st }));
        };

        async Task<object?> Act(JsonElement m)
        {
            string type = m.TryGetProperty("type", out var t) ? t.GetString() ?? "" : "";
            string id = m.TryGetProperty(type == "key" ? "id" : "action", out var x) ? x.GetString() ?? "" : "";
            if (type == "house") { if (house.Take(m) is { } json) lan?.Broadcast(json); return null; }
            if (type is not ("action" or "key")) return null;
            if (!S.Actions) return new { type = "result", action = id, status = "disabled" };
            if (type == "action") return new { type = "result", action = id, status = await link.Trigger(id) };
            S.Keys.TryGetValue(id, out var combo);
            return new { type = "result", action = id, status = await Task.Run(() => XKeys.Press(combo)) };
        }

        try
        {
            lan = new LanServer(web, S.Pin, Act,
                () => new[] { JsonSerializer.Serialize(new { type = "status", status = link.Status }) }.Concat(lastFrame != null ? [lastFrame] : Array.Empty<string>()).Concat(house.Latest is { } h ? [h] : Array.Empty<string>()), S.Port);
        }
        catch (Exception e) { Console.Error.WriteLine($"Can't open port {S.Port}: {e.Message}"); return 1; }

        Console.WriteLine("Starboard for Linux (unofficial fan tool, not made or endorsed by Cloud Imperium Games)");
        Console.WriteLine($"  This computer:   http://localhost:{S.Port}/index.html          (add ?touch for the tap version)");
        var addr = LanServer.LanAddress();
        if (addr != null && S.Port != LanServer.Port) addr = addr.Replace(":" + LanServer.Port + "/", ":" + S.Port + "/");
        Console.WriteLine($"  Tablet or phone: {addr ?? $"http://<this PC>:{S.Port}/"}   code {S.Pin}");
        Console.WriteLine("  Telemetry stays on this computer and your own network. Ctrl+C to stop.");

        var done = new TaskCompletionSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; done.TrySetResult(); };
        AppDomain.CurrentDomain.ProcessExit += (_, _) => done.TrySetResult();
        await done.Task;
        lan.Dispose(); link.Dispose();
        return 0;
    }

    static string? FindWeb()
    {
        var b = AppContext.BaseDirectory;
        foreach (var d in new[] { Path.Combine(b, "web"), b, Path.Combine(b, ".."), "/usr/share/spacesimpit/web" })
            if (File.Exists(Path.Combine(d, "index.html"))) return Path.GetFullPath(d);
        return null;
    }

    static void Setup(LinkSettings S)
    {
        Console.WriteLine("Starboard setup. Press Enter to keep a value.");
        Console.Write($"Passphrase from Options > Comms ({(S.Passphrase.Length > 0 ? "set" : "empty = read it from the game")}), or - to clear: ");
        var p = ReadSecret();
        if (p == "-") S.Passphrase = ""; else if (p.Length > 0) S.Passphrase = p;
        Console.Write($"Send game actions when I press buttons (y/n) [{(S.Actions ? "y" : "n")}]: ");
        var a = Console.ReadLine()?.Trim().ToLowerInvariant();
        if (a is "y" or "n") S.Actions = a == "y";
        Console.Write($"Port [{S.Port}]: ");
        if (int.TryParse(Console.ReadLine(), out var port) && port is > 1023 and < 65536) S.Port = port;
        Console.WriteLine("Tap keys: the key you bound in Star Citizen, written like ralt+KeyF, ctrl+Numpad8 or F7 (needs xdotool, X11 or XWayland). - clears.");
        foreach (var id in KeyIds)
        {
            Console.Write($"  {id} [{(S.Keys.TryGetValue(id, out var k) ? k : "not set")}]: ");
            var v = Console.ReadLine()?.Trim() ?? "";
            if (v == "-") S.Keys.Remove(id); else if (v.Length > 0) S.Keys[id] = v;
        }
        S.Save();
        Console.WriteLine("Saved to " + LinkSettings.Dir + "/link.json");
    }

    static string ReadSecret()
    {
        var sb = new System.Text.StringBuilder();
        if (Console.IsInputRedirected) return Console.ReadLine()?.Trim() ?? "";
        while (true)
        {
            var k = Console.ReadKey(true);
            if (k.Key == ConsoleKey.Enter) break;
            if (k.Key == ConsoleKey.Backspace) { if (sb.Length > 0) sb.Length--; continue; }
            if (k.KeyChar >= 0x20 && k.KeyChar <= 0x7e) sb.Append(k.KeyChar);
        }
        Console.WriteLine();
        return sb.ToString().Trim();
    }

    // checks the frame mapping without the game
    static int SelfTest()
    {
        var f = new Sc.Game.Telemetry.V1.TelemetryStreamResponse
        {
            Game = new() { State = Sc.Game.Telemetry.V1.GameState.InGame, Debug = new() { Fps = 61.4f, FrameTimeMs = 16.3f, Vram = new() { UsedMb = 9000, BudgetMb = 16000 } } },
            Actor = new()
            {
                Vitals = new() { Health = new() { Current = 80, Max = 100 }, Oxygen = new() { Current = 50, Max = 100 }, Pressure = 1, Gravity = 1 },
                State = new()
                {
                    Locomotion = Sc.Game.Telemetry.V1.ActorLocomotionState.Seated, CrewRole = Sc.Game.Telemetry.V1.ActorCrewRole.Pilot, UecBalance = 12345,
                    Location = new() { Hierarchy = { new Sc.Game.Telemetry.V1.LocationName { DisplayName = "Stanton" }, new Sc.Game.Telemetry.V1.LocationName { DisplayName = "Hurston" }, new Sc.Game.Telemetry.V1.LocationName { DisplayName = "Lorville" } }, ArmisticeZone = true },
                    TrackedContract = new() { Revision = 3, Details = new() { Title = "Test", ObjectivesCompleted = 1, ObjectivesTotal = 3, CurrentObjective = new() { Text = "Go there" } } },
                },
            },
            Vehicle = new()
            {
                State = new()
                {
                    Name = "Gladius", Health = 0.9f,
                    Shields = new() { Level = 0.8f, Faces = { 1f, 0.5f, 0.75f, 0.25f } },
                    Flight = new() { State = new() { IsLanded = false, Gear = Sc.Game.Telemetry.V1.VehicleComponentDeploymentState.Retracted }, Instruments = new() { Speed = 210, Altitude = 1200, HydrogenFuel = 0.6f } },
                    Annunciators = new() { Misl = Sc.Game.Telemetry.V1.VehicleAnnunciator.Types.AnnunciatorState.MajorFlashing },
                    QuantumTravel = new() { State = Sc.Game.Telemetry.V1.QuantumTravelState.Idle },
                },
            },
        };
        var m = new Mapper();
        var o = m.Apply(f);
        Console.WriteLine(o.ToJsonString(new JsonSerializerOptions { WriteIndented = false }));
        f.Actor.State.TrackedContract.Details = null;          // same revision, no details: must keep the contract
        var o2 = m.Apply(f);
        bool ok = o["game"]!["regime"]!.GetValue<string>() == "atmo" && o["ship"]!["shields"]!["a"]!.GetValue<double>() == 0.5
            && o2["contract"]!["title"]!.GetValue<string>() == "Test" && o["loc"]!["body"]!.GetValue<string>() == "Hurston";
        Console.WriteLine(ok ? "SELFTEST OK" : "SELFTEST FAILED");
        return ok ? 0 : 2;
    }
}

/// Linux: presses the player's own key binding with xdotool, only while the Star Citizen window is in front.
static class XKeys
{
    static readonly Dictionary<string, string> Mods = new(StringComparer.OrdinalIgnoreCase)
    { ["ctrl"] = "Control_L", ["lctrl"] = "Control_L", ["rctrl"] = "Control_R", ["shift"] = "Shift_L", ["lshift"] = "Shift_L", ["rshift"] = "Shift_R", ["alt"] = "Alt_L", ["lalt"] = "Alt_L", ["ralt"] = "Alt_R" };

    static string? Sym(string code)
    {
        if (code.StartsWith("Key") && code.Length == 4) return code[3..].ToLowerInvariant();
        if (code.StartsWith("Digit") && code.Length == 6) return code[5..];
        if (code.StartsWith("Numpad") && code.Length == 7 && char.IsDigit(code[6])) return "KP_" + code[6];
        if (code.Length is 2 or 3 && code[0] == 'F' && int.TryParse(code[1..], out var n) && n is >= 1 and <= 12) return code;
        return code switch
        {
            "NumpadAdd" => "KP_Add", "NumpadSubtract" => "KP_Subtract", "NumpadMultiply" => "KP_Multiply", "NumpadDivide" => "KP_Divide",
            "NumpadEnter" => "KP_Enter", "NumpadDecimal" => "KP_Decimal", "ArrowUp" => "Up", "ArrowDown" => "Down", "ArrowLeft" => "Left", "ArrowRight" => "Right",
            "Insert" => "Insert", "Delete" => "Delete", "Home" => "Home", "End" => "End", "PageUp" => "Prior", "PageDown" => "Next", "Space" => "space",
            "Tab" => "Tab", "Enter" => "Return", "Backspace" => "BackSpace", "Minus" => "minus", "Equal" => "equal", "BracketLeft" => "bracketleft",
            "BracketRight" => "bracketright", "Semicolon" => "semicolon", "Quote" => "apostrophe", "Backquote" => "grave", "Backslash" => "backslash",
            "Comma" => "comma", "Period" => "period", "Slash" => "slash", _ => null,
        };
    }

    public static string Press(string? combo)
    {
        if (string.IsNullOrWhiteSpace(combo)) return "no_key";
        var parts = combo.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var syms = new List<string>();
        foreach (var p in parts)
        {
            var s = Mods.TryGetValue(p, out var mm) ? mm : Sym(p);
            if (s == null) return "bad_key";
            syms.Add(s);
        }
        if (Mods.ContainsKey(parts[^1])) return "bad_key";
        var name = Run("xdotool", "getactivewindow getwindowname");
        if (name == null) return "unsupported";
        if (!name.Contains("Star Citizen", StringComparison.OrdinalIgnoreCase)) return "not_focused";
        return Run("xdotool", "key --clearmodifiers --delay 45 " + string.Join("+", syms)) != null ? "ok" : "unsupported";
    }

    static string? Run(string exe, string args)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo(exe, args) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false });
            if (p == null) return null;
            var o = p.StandardOutput.ReadToEnd();
            if (!p.WaitForExit(2000)) { p.Kill(); return null; }
            return p.ExitCode == 0 ? o.Trim() : null;
        }
        catch { return null; }
    }
}
