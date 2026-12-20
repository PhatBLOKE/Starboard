// The game link ("pit-bridge" built in): reads Star Citizen's own local telemetry service
// (CIG's Game Telemetry API, gRPC on 127.0.0.1:2942) and turns each frame into the panel's state shape.
// It only reads, except when the player presses a button, which sends that one documented game action.
// The passphrase is never logged, shown or sent anywhere but the game on this PC.
using System.Diagnostics;
using System.Text.Json.Nodes;
using System.Xml;
using Grpc.Core;
using Grpc.Net.Client;
using Sc.Game.Telemetry.V1;

namespace SpaceSimPit;

sealed class GameLink : IDisposable
{
    const string Address = "http://127.0.0.1:2942";
    static readonly string[] DefaultRoots =
    [
        @"C:\Program Files\Roberts Space Industries\StarCitizen\LIVE",
        @"C:\Program Files\Roberts Space Industries\StarCitizen\PTU",
        @"C:\Program Files\Roberts Space Industries\StarCitizen\EPTU",
        @"C:\Program Files\Roberts Space Industries\StarCitizen\TECH-PREVIEW",
    ];

    readonly Func<string> typedPassphrase;   // from app settings (Setup); empty = find it in the game profile
    readonly CancellationTokenSource cts = new();
    GameTelemetryService.GameTelemetryServiceClient? client;
    Metadata? auth;
    string? pass;
    public string PassSource { get; private set; } = "";   // "setup" | "game" | ""
    public string Status { get; private set; } = "starting";

    /// a state message ({type:'state',data}) as JSON text, about 15 a second while live
    public event Action<string>? Frame;
    /// link status changed: live | connecting | waiting for game | no passphrase | passphrase rejected | telemetry off | busy | in menu | loading
    public event Action<string>? StatusChanged;

    public GameLink(Func<string> typedPassphrase)
    {
        this.typedPassphrase = typedPassphrase;
        _ = Task.Run(() => Run(cts.Token));
    }

    public void Dispose() { cts.Cancel(); }

    /// forget the cached passphrase (e.g. it was typed or cleared in Setup) and reconnect
    public void Reset() { pass = null; restart?.Cancel(); }
    CancellationTokenSource? restart;

    void SetStatus(string s)
    {
        if (s == Status) return;
        Status = s;
        StatusChanged?.Invoke(s);
    }

    async Task Run(CancellationToken ct)
    {
        int backoff = 1000;
        while (!ct.IsCancellationRequested)
        {
            restart = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var rt = restart.Token;
            try
            {
                pass ??= FindPassphrase();
                if (pass == null) { SetStatus("no passphrase"); await Task.Delay(5000, rt); continue; }
                auth = new Metadata { { "authorization", "Bearer " + pass } };
                var channel = GrpcChannel.ForAddress(Address, new GrpcChannelOptions
                {
                    MaxReceiveMessageSize = 1024 * 1024,
                    HttpHandler = new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(5), KeepAlivePingDelay = TimeSpan.FromSeconds(20), KeepAlivePingTimeout = TimeSpan.FromSeconds(10) },
                });
                client = new GameTelemetryService.GameTelemetryServiceClient(channel);
                if (Status is not ("waiting for game")) SetStatus("connecting");
                using var call = client.TelemetryStream(new TelemetryStreamRequest(), auth, cancellationToken: rt);
                var map = new Mapper();
                long lastSent = 0;
                await foreach (var f in call.ResponseStream.ReadAllAsync(rt))
                {
                    backoff = 1000;
                    var gs = f.Game?.State ?? GameState.Unspecified;
                    SetStatus(gs == GameState.Loading ? "loading" : gs == GameState.FrontEnd ? "in menu" : "live");
                    long now = Stopwatch.GetTimestamp();
                    var data = map.Apply(f);
                    if (Stopwatch.GetElapsedTime(lastSent, now).TotalMilliseconds < 66) continue;   // about 15 a second is plenty for a display
                    lastSent = now;
                    Frame?.Invoke(new JsonObject { ["type"] = "state", ["data"] = data }.ToJsonString());
                }
                SetStatus("waiting for game");
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { backoff = 250; }
            catch (OperationCanceledException) { break; }
            catch (RpcException e)
            {
                switch (e.StatusCode)
                {
                    case StatusCode.Unauthenticated: SetStatus("passphrase rejected"); pass = null; backoff = 5000; break;
                    case StatusCode.ResourceExhausted: SetStatus("busy"); backoff = 5000; break;
                    case StatusCode.PermissionDenied: SetStatus("telemetry off"); backoff = 5000; break;
                    case StatusCode.Cancelled when ct.IsCancellationRequested: return;
                    default: SetStatus("waiting for game"); break;
                }
            }
            catch (Exception) { SetStatus("waiting for game"); }
            client = null;
            try { await Task.Delay(backoff, ct); } catch { break; }
            backoff = Math.Min(backoff * 2, 5000);
        }
    }

    // ---------------------------------------------------------------- actions (player presses only)
    static readonly Dictionary<TriggerGameActionStatus, string> ActStatus = new()
    {
        [TriggerGameActionStatus.Ok] = "ok", [TriggerGameActionStatus.UnknownAction] = "unknown_action",
        [TriggerGameActionStatus.MapInactive] = "map_inactive", [TriggerGameActionStatus.RateLimited] = "rate_limited",
        [TriggerGameActionStatus.Failed] = "failed", [TriggerGameActionStatus.HoldNotAllowed] = "hold_not_allowed",
        [TriggerGameActionStatus.Filtered] = "filtered",
    };

    /// sends one game action the player pressed; returns ok or why not
    public async Task<string> Trigger(string action)
    {
        var c = client;
        if (c == null || auth == null || Status != "live") return "offline";
        if (action.Length is 0 or > 96 || !action.All(ch => char.IsAsciiLetterOrDigit(ch) || ch == '_')) return "unknown_action";
        try
        {
            var r = await c.TriggerGameActionAsync(new TriggerGameActionRequest { ActionName = action }, auth, deadline: DateTime.UtcNow.AddSeconds(5));
            return ActStatus.TryGetValue(r.Status, out var s) ? s : "failed";
        }
        catch (RpcException e) when (e.StatusCode == StatusCode.PermissionDenied || e.StatusCode == StatusCode.FailedPrecondition) { return "disabled"; }
        catch (RpcException e) when (e.StatusCode == StatusCode.ResourceExhausted) { return "rate_limited"; }
        catch { return "offline"; }
    }

    // ---------------------------------------------------------------- passphrase
    string? FindPassphrase()
    {
        var typed = typedPassphrase().Trim();
        if (typed.Length > 0) { PassSource = "setup"; return typed; }
        foreach (var root in Roots())
            foreach (var file in ProfileFiles(root))
            {
                var p = ReadPassphrase(file);
                if (p != null) { PassSource = "game"; return p; }
            }
        PassSource = "";
        return null;
    }

    // the running game's channel folder first (StarCitizen.exe sits in <channel>\Bin64), else the default installs
    static IEnumerable<string> Roots()
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in OperatingSystem.IsWindows() ? Process.GetProcessesByName("StarCitizen") : [])
        {
            string? root = null;
            try { var exe = p.MainModule?.FileName; if (exe != null) root = Path.GetDirectoryName(Path.GetDirectoryName(exe)); } catch { }
            finally { p.Dispose(); }
            if (root != null && seen.Add(root)) yield return root;
        }
        foreach (var r in DefaultRoots) if (Directory.Exists(r) && seen.Add(r)) yield return r;
        // Linux (Wine, Proton, Lutris, the LUG helper): SC_ROOT, then the usual prefixes
        if (!OperatingSystem.IsWindows())
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var bases = new List<string>();
            var env = Environment.GetEnvironmentVariable("SC_ROOT");
            if (!string.IsNullOrWhiteSpace(env)) bases.Add(env);
            foreach (var pre in new[] { "Games/star-citizen", "Games/StarCitizen", ".wine", "Games/star-citizen-lug", ".local/share/lutris/prefixes/star-citizen" })
                bases.Add(Path.Combine(home, pre, "drive_c", "Program Files", "Roberts Space Industries", "StarCitizen"));
            foreach (var b in bases)
            {
                if (Directory.Exists(Path.Combine(b, "USER")) && seen.Add(b)) { yield return b; continue; }   // SC_ROOT may point at the channel itself
                foreach (var ch in new[] { "LIVE", "PTU", "EPTU", "TECH-PREVIEW" })
                {
                    var r = Path.Combine(b, ch);
                    if (Directory.Exists(r) && seen.Add(r)) yield return r;
                }
            }
        }
    }

    // <channel>\USER\Client\<n>\Profiles\default\attributes.xml, newest first
    static IEnumerable<string> ProfileFiles(string root)
    {
        var list = new List<FileInfo>();
        try
        {
            var user = Child(root, "USER"); var clients = user == null ? null : Child(user, "Client");
            if (clients == null) return [];
            foreach (var c in Directory.GetDirectories(clients))
            {
                var prof = Child(c, "Profiles"); var def = prof == null ? null : Child(prof, "default");
                var f = def == null ? null : new FileInfo(Path.Combine(def, "attributes.xml"));
                if (f is { Exists: true }) list.Add(f);
            }
        }
        catch { }
        return list.OrderByDescending(f => f.LastWriteTimeUtc).Select(f => f.FullName);
    }

    // Windows ignores case; on Linux the folder may be "profiles" or "Default"
    static string? Child(string dir, string name)
    {
        var exact = Path.Combine(dir, name);
        if (Directory.Exists(exact) || OperatingSystem.IsWindows()) return Directory.Exists(exact) ? exact : null;
        try { return Directory.GetDirectories(dir).FirstOrDefault(d => Path.GetFileName(d).Equals(name, StringComparison.OrdinalIgnoreCase)); } catch { return null; }
    }

    static string? ReadPassphrase(string file)
    {
        try
        {
            using var r = XmlReader.Create(file, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            while (r.Read())
                if (r.NodeType == XmlNodeType.Element && r.Name == "Attr" && r.GetAttribute("name") == "GameTelemetryPassphrase")
                {
                    var v = (r.GetAttribute("value") ?? "").Trim();
                    return v.Length is > 0 and <= 128 && v.All(ch => ch >= 0x20 && ch <= 0x7e) ? v : null;
                }
        }
        catch { }
        return null;
    }
}

/// Turns telemetry frames into the panel's state (see the comment at the top of index.html).
sealed class Mapper
{
    uint contractRev = uint.MaxValue;
    JsonObject contract = EmptyContract();

    static JsonObject EmptyContract() => new() { ["title"] = "", ["giver"] = "", ["objective"] = "", ["done"] = null, ["total"] = null, ["expires"] = null };
    static double R(float v) => v > 1.001f ? v / 100.0 : Math.Max(0, (double)v);       // ratios: accept 0..1 or 0..100
    static double? G(Gauge? g) => g == null || g.Max <= 0 ? null : Math.Round(Math.Clamp(g.Current / g.Max, 0, 1), 3);
    static double Rd(double v, int d = 2) => Math.Round(v, d);

    static string Ann(VehicleAnnunciator.Types.AnnunciatorState s) => s switch
    {
        VehicleAnnunciator.Types.AnnunciatorState.Nominal => "nominal",
        VehicleAnnunciator.Types.AnnunciatorState.MinorFlashing => "minor_flash",
        VehicleAnnunciator.Types.AnnunciatorState.MinorOn => "minor",
        VehicleAnnunciator.Types.AnnunciatorState.MajorFlashing => "major_flash",
        VehicleAnnunciator.Types.AnnunciatorState.MajorOn => "major",
        _ => "off",
    };
    static string Deploy(VehicleComponentDeploymentState s) => s switch
    {
        VehicleComponentDeploymentState.Deployed => "down",
        VehicleComponentDeploymentState.Deploying or VehicleComponentDeploymentState.Retracting => "moving",
        _ => "up",
    };

    public JsonObject Apply(TelemetryStreamResponse f)
    {
        var o = new JsonObject();
        var actor = f.Actor;
        var veh = f.Vehicle?.State;

        // where am I: atmo | space | onfoot | eva | unknown
        string regime = "unknown";
        var loco = actor?.State?.Locomotion ?? ActorLocomotionState.Unspecified;
        if (loco == ActorLocomotionState.OnFoot) regime = "onfoot";
        else if (loco == ActorLocomotionState.Eva) regime = "eva";
        else if (veh != null && veh.Flight != null)
            regime = veh.Flight.Instruments?.HasAltitude == true || veh.Type is VehicleType.Ground or VehicleType.Boat or VehicleType.Gravlev ? "atmo" : "space";
        if (f.Game != null && f.Game.State is GameState.FrontEnd or GameState.Loading) regime = "unknown";
        o["game"] = new JsonObject { ["state"] = f.Game?.State.ToString() ?? "", ["regime"] = regime, ["menu"] = f.Game?.MenuOpen ?? false };

        if (actor != null)
        {
            var v = actor.Vitals; var st = actor.State; var env = actor.Environment;
            var pl = new JsonObject();
            if (st != null)
            {
                pl["role"] = st.CrewRole switch { ActorCrewRole.Pilot => "pilot", ActorCrewRole.Gunner => "gunner", ActorCrewRole.Crew => "crew", _ => "" };
                pl["uec"] = st.UecBalance;
                pl["seat"] = st.SeatName;
                pl["opMode"] = st.HasOperatorMode ? st.OperatorMode.ToString().ToLowerInvariant() : "";
            }
            if (v != null)
            {
                void Set(string k, double? x) { if (x != null) pl[k] = x; }
                Set("health", G(v.Health)); Set("o2", G(v.Oxygen)); Set("hunger", G(v.Hunger)); Set("thirst", G(v.Thirst));
                pl["heartRate"] = v.HeartRate > 0 ? Math.Round(v.HeartRate) : null;
                pl["temp"] = v.BodyTemperature != null ? Rd(v.BodyTemperature.Current, 1) : null;
                pl["drunk"] = v.IntoxicationLevel;
            }
            o["player"] = pl;
            var e = new JsonObject();
            if (env != null) { e["radiation"] = Rd(env.AmbientRadiationRate, 3); e["extTemp"] = Rd(env.ExternalTemperature, 1); e["breathable"] = env.BreathableAtmosphere; }
            if (v != null) { e["gravity"] = Rd(v.Gravity, 2); e["pressure"] = Math.Round(v.Pressure * 1013.25); }
            e["lightAmp"] = (f.Turret?.LightAmplification ?? false) || (veh?.Flight?.Settings?.FlightLightAmplification ?? false);
            o["env"] = e;
            if (st != null)
            {
                var loc = new JsonObject { ["crimeStat"] = st.CrimeStat };
                if (st.Location != null)
                {
                    var h = st.Location.Hierarchy.Select(x => x.DisplayName).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
                    loc["body"] = h.Count >= 2 ? h[^2] : h.Count == 1 ? h[0] : "";
                    loc["zone"] = h.Count >= 2 ? h[^1] : "";
                    loc["jurisdiction"] = st.Location.Jurisdiction?.DisplayName ?? "";
                    loc["armistice"] = st.Location.ArmisticeZone;
                }
                o["loc"] = loc;
                // contract details come once per revision: keep them until the revision changes or it is dropped
                var tc = st.TrackedContract;
                if (tc == null || tc.Revision == 0) { contractRev = 0; contract = EmptyContract(); }
                else if (tc.Revision != contractRev && tc.Details != null)
                {
                    contractRev = tc.Revision;
                    var d = tc.Details;
                    contract = new JsonObject
                    {
                        ["title"] = d.Title, ["giver"] = d.GiverName, ["objective"] = d.CurrentObjective?.Text ?? "",
                        ["done"] = d.ObjectivesTotal > 0 ? d.ObjectivesCompleted : null, ["total"] = d.ObjectivesTotal > 0 ? d.ObjectivesTotal : null,
                        ["expires"] = d.HasEndsAtUnixMs ? d.EndsAtUnixMs : null,
                    };
                }
                o["contract"] = contract.DeepClone();
            }
        }

        if (veh != null)
        {
            var s = new JsonObject
            {
                ["name"] = string.IsNullOrWhiteSpace(veh.Name) ? veh.ClassName : veh.Name,
                ["manufacturer"] = veh.Manufacturer,
                ["lights"] = veh.LightsEnabled,
            };
            if (veh.HasHealth) s["hull"] = Rd(R(veh.Health), 3);
            if (veh.MasterMode != null) s["mode"] = veh.MasterMode.Mode switch { VehicleMasterMode.Navigation => "NAV", VehicleMasterMode.Stealth => "STEALTH", _ => "SCM" };
            var fl = veh.Flight;
            if (fl != null)
            {
                var ins = fl.Instruments;
                if (ins != null)
                {
                    s["speed"] = Math.Round(ins.Speed, 1); s["vspeed"] = Math.Round(ins.VerticalSpeedIndicator, 1); s["heading"] = Math.Round(ins.Heading, 1);
                    s["radarAlt"] = ins.RadarAltitude > 0 ? Math.Round(ins.RadarAltitude) : null;
                    s["alt"] = ins.HasAltitude ? Math.Round(ins.Altitude) : null;
                    s["atmo"] = ins.AtmosphericDensity > 0 ? Rd(ins.AtmosphericDensity, 3) : null;
                    if (ins.GMeter != null) { s["gload"] = Rd(ins.GMeter.Current, 2); s["gmax"] = ins.GMeter.Max > 0 ? Rd(ins.GMeter.Max, 1) : null; }
                    s["fuel"] = new JsonObject { ["h2"] = Rd(R(ins.HydrogenFuel), 3), ["qt"] = ins.HasQuantumFuel ? Rd(R(ins.QuantumFuel), 3) : null };
                    if (ins.Boost != null) s["boost"] = new JsonObject { ["reserve"] = Rd(R(ins.Boost.Reserves), 3), ["output"] = Rd(R(ins.Boost.Output), 3), ["engaged"] = ins.Boost.Engaged, ["critical"] = ins.Boost.Critical };
                }
                if (fl.State != null)
                {
                    s["landed"] = fl.State.IsLanded;
                    if (fl.State.HasGear) s["gear"] = Deploy(fl.State.Gear);
                }
                var c = fl.Settings;
                if (c != null)
                    s["ifcs"] = new JsonObject
                    {
                        ["coupled"] = c.IfcsCoupled?.Active ?? true, ["gsafe"] = c.IfcsGSafe?.Active ?? false, ["esp"] = c.IfcsEsp?.Active ?? false,
                        ["gravcomp"] = c.IfcsGravityCompensation?.Active ?? false, ["limiter"] = c.IfcsSpeedLimiter?.Active ?? false,
                        ["prox"] = c.IfcsProximityAssist?.Active ?? false, ["cruise"] = c.IfcsCruiseMode?.Active ?? false,
                    };
            }
            if (veh.Doors != null)
            {
                s["doors"] = veh.Doors.OpenState == VehicleDoorState.Types.DoorOpenState.Opened ? "open" : "closed";
                s["doorsLocked"] = veh.Doors.LockState == VehicleDoorState.Types.DoorLockState.Locked;
            }
            if (veh.Power != null)
            {
                var p = veh.Power;
                s["power"] = new JsonObject
                {
                    ["Plant"] = p.Powerplants, ["Eng"] = p.Engines, ["Shld"] = p.ShieldGenerators, ["Emit"] = p.ShieldEmitters, ["Wpn"] = p.Weapons,
                    ["Cool"] = p.Coolers, ["Life"] = p.LifeSupport, ["Grav"] = p.GravityGenerators, ["Sens"] = p.Sensors,
                };
            }
            if (veh.Shields != null)
            {
                var fc = veh.Shields.Faces;
                double lv = Rd(R(veh.Shields.Level), 3);
                double Face(int i) => i < fc.Count ? Rd(R(fc[i]), 3) : lv;     // order: front, back, left, right
                s["shields"] = new JsonObject { ["f"] = Face(0), ["a"] = Face(1), ["l"] = Face(2), ["r"] = Face(3) };
                s["shieldLevel"] = lv;
            }
            if (veh.Annunciators != null)
            {
                var a = veh.Annunciators;
                s["ann"] = new JsonObject
                {
                    ["pwr"] = Ann(a.Pwr), ["wpn"] = Ann(a.Wpn), ["thr"] = Ann(a.Thr), ["shld"] = Ann(a.Shld), ["cool"] = Ann(a.Cool),
                    ["qdrv"] = Ann(a.Qdrv), ["radr"] = Ann(a.Radr), ["prox"] = Ann(a.Prox), ["hit"] = Ann(a.Hit), ["misl"] = Ann(a.Misl),
                };
            }
            if (f.Weapons != null)
            {
                var w = f.Weapons;
                s["wpn"] = new JsonObject
                {
                    ["preset"] = w.PresetName, ["ready"] = w.Weapons.Count(x => x.ReadyToFire), ["total"] = w.Weapons.Count,
                    ["powered"] = w.Weapons.Count(x => x.IsPowered),
                    ["gimbalLocked"] = w.Settings?.GimbalsLocked ?? false, ["stagger"] = w.Settings?.StaggeredFire ?? false,
                };
                s["cm"] = new JsonObject
                {
                    ["decoy"] = w.Countermeasures.Where(x => x.Type == Countermeasures.Types.CountermeasureType.Decoy).Sum(x => (long)x.Amount),
                    ["noise"] = w.Countermeasures.Where(x => x.Type == Countermeasures.Types.CountermeasureType.Noise).Sum(x => (long)x.Amount),
                };
            }
            o["ship"] = s;
            var q = veh.QuantumTravel;
            if (q != null)
                o["qt"] = new JsonObject
                {
                    ["state"] = q.State switch
                    {
                        QuantumTravelState.Idle => "idle", QuantumTravelState.Aligning => "aligning", QuantumTravelState.Traveling => "traveling",
                        QuantumTravelState.Cooldown => "cooldown", _ => "off",
                    },
                    ["spool"] = Rd(R(q.SpoolRatio), 3), ["calib"] = Rd(R(q.CalibrationRatio), 3),
                    ["eta"] = q.HasEtaSeconds ? Math.Round(q.EtaSeconds) : null,
                    ["dist"] = q.HasRemainingDistanceM ? Math.Round(q.RemainingDistanceM) : null,
                    ["dest"] = q.Destination?.DisplayName ?? "",
                };
        }

        var dbg = f.Game?.Debug;
        if (dbg != null)
            o["debug"] = new JsonObject
            {
                ["fps"] = Math.Round(dbg.Fps), ["frameMs"] = Rd(dbg.FrameTimeMs, 1), ["gpuMs"] = dbg.HasGpuMs ? Rd(dbg.GpuMs, 1) : null,
                ["vramUsed"] = dbg.Vram != null ? Rd(dbg.Vram.UsedMb / 1024.0, 1) : null, ["vramTotal"] = dbg.Vram != null ? Rd(dbg.Vram.BudgetMb / 1024.0, 1) : null,
                ["ping"] = dbg.Network != null ? Math.Round(dbg.Network.PingMs) : null, ["loss"] = dbg.Network != null ? Rd(dbg.Network.PacketLossPercent, 1) : null,
                ["serverFps"] = dbg.Server != null ? Math.Round(dbg.Server.Fps) : null,
            };
        return o;
    }
}
