// Instant commands (no AI, no internet) and instant status answers read from the game's own telemetry.
// Only what the player says fires anything: nothing here reacts to the game on its own.
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace SpaceSimPit;

sealed record Command(string[] Say, string? Action, string? Keys, string? Reply);

static partial class Commands
{
    public static List<Command> List { get; private set; } = [];
    public static string FilePath => Path.Combine(Settings.Folder, "commands.json");

    /// actions that need "confirm" said straight after
    public static readonly HashSet<string> Dangerous = ["v_eject", "v_self_destruct", "v_emergency_exit", "v_jettison_volatile_cargo"];

    public static string Load()
    {
        try
        {
            Directory.CreateDirectory(Settings.Folder);
            if (!File.Exists(FilePath)) File.Copy(Path.Combine(AppContext.BaseDirectory, "defaults", "commands.json"), FilePath);
            using var doc = JsonDocument.Parse(File.ReadAllText(FilePath), new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            var l = new List<Command>();
            foreach (var c in doc.RootElement.GetProperty("commands").EnumerateArray())
            {
                string? S(string k) => c.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String && v.GetString()!.Trim().Length > 0 ? v.GetString()!.Trim() : null;
                var say = c.TryGetProperty("say", out var s) ? s.EnumerateArray().Select(x => Norm(x.GetString() ?? "")).Where(x => x.Length > 0).ToArray() : [];
                if (say.Length > 0) l.Add(new Command(say, S("action"), S("keys"), S("reply")));
            }
            List = l;
            return $"{l.Count} instant commands loaded";
        }
        catch (Exception e) { return "commands.json has a mistake in it: " + e.Message; }
    }

    /// lower case, no punctuation, no filler, so "Gear down, please!" == "gear down"
    public static string Norm(string s)
    {
        s = s.ToLowerInvariant().Replace("-", " ");
        s = NonWord().Replace(s, " ");
        s = " " + s + " ";
        for (string prev = ""; prev != s;) { prev = s; s = Filler().Replace(s, " "); }
        return Spaces().Replace(s, " ").Trim();
    }

    public static Command? Match(string said)
    {
        var n = Norm(said);
        if (n.Length == 0) return null;
        foreach (var c in List) if (c.Say.Contains(n)) return c;
        return null;
    }

    // ------------------------------------------------------------------ status answers (spoken from telemetry)
    public static string? Status(string said, JsonNode? s)
    {
        var n = " " + Norm(said) + " ";
        if (s == null) return null;
        bool Has(params string[] w) => w.Any(x => n.Contains(" " + x + " "));
        bool Ask() => Has("what", "whats", "how", "hows", "status", "report", "check", "where", "wheres", "much", "many", "level", "left", "any");
        if (!Ask()) return null;

        var ship = s["ship"];
        string Pct(JsonNode? v) => v == null ? "unknown" : $"{Math.Round(v.GetValue<double>() * 100)} percent";

        if (Has("fuel", "hydrogen") && !Has("quantum")) return ship?["fuel"]?["h2"] == null ? "No ship fuel reading." : $"Hydrogen fuel {Pct(ship["fuel"]!["h2"])}" + (ship["fuel"]!["qt"] != null ? $", quantum fuel {Pct(ship["fuel"]!["qt"])}." : ".");
        if (Has("quantum") && Has("fuel")) return ship?["fuel"]?["qt"] == null ? "No quantum fuel reading." : $"Quantum fuel {Pct(ship["fuel"]!["qt"])}.";
        if (Has("shield", "shields"))
        {
            var sh = ship?["shields"];
            if (sh == null) return "No shield reading.";
            return $"Shields: front {Pct(sh["f"])}, rear {Pct(sh["a"])}, left {Pct(sh["l"])}, right {Pct(sh["r"])}.";
        }
        if (Has("hull", "damage", "damaged")) return ship?["hull"] == null ? "No hull reading." : $"Hull at {Pct(ship["hull"])}.";
        if (Has("speed", "fast")) return ship?["speed"] == null ? "No speed reading." : $"{Math.Round(ship["speed"]!.GetValue<double>())} metres per second.";
        if (Has("altitude", "high", "height")) { var a = ship?["radarAlt"] ?? ship?["alt"]; return a == null ? "No altitude reading." : $"{Math.Round(a.GetValue<double>())} metres."; }
        if (Has("where", "location", "wheres"))
        {
            var loc = s["loc"];
            var body = loc?["body"]?.GetValue<string>() ?? ""; var zone = loc?["zone"]?.GetValue<string>() ?? "";
            if (body.Length == 0 && zone.Length == 0) return "No location fix.";
            return string.Join(", ", new[] { zone, body }.Where(x => x.Length > 0)) + ((loc?["armistice"]?.GetValue<bool>() ?? false) ? ". Armistice zone." : ".");
        }
        if (Has("crimestat", "crime", "wanted")) { var c = s["loc"]?["crimeStat"]; return c == null ? "No reading." : c.GetValue<int>() == 0 ? "You're clean. No CrimeStat." : $"CrimeStat {c.GetValue<int>()}."; }
        if (Has("money", "wallet", "credits", "auec", "uec", "balance")) { var u = s["player"]?["uec"]; return u == null ? "No wallet reading." : $"{u.GetValue<long>():N0} aUEC."; }
        if (Has("oxygen", "o2", "air")) return s["player"]?["o2"] == null ? "No oxygen reading." : $"Oxygen {Pct(s["player"]!["o2"])}.";
        if (Has("health", "hurt", "injured")) return s["player"]?["health"] == null ? "No health reading." : $"Health {Pct(s["player"]!["health"])}.";
        if (Has("eta", "arrive", "arrival", "long") && s["qt"]?["eta"] != null) return $"Arriving in {Math.Round(s["qt"]!["eta"]!.GetValue<double>())} seconds.";
        if (Has("mission", "contract", "objective"))
        {
            var c = s["contract"];
            var t = c?["title"]?.GetValue<string>() ?? "";
            if (t.Length == 0) return "No contract tracked.";
            var o = c?["objective"]?.GetValue<string>() ?? "";
            return o.Length > 0 ? $"{t}. Next: {o}." : t + ".";
        }
        return null;
    }

    /// a short, safe summary of the game state for the AI (box route only, and only if the player allows it)
    public static string Summary(JsonNode? s)
    {
        if (s == null) return "No game data.";
        var o = new JsonObject
        {
            ["where"] = s["game"]?["regime"]?.DeepClone(),
            ["role"] = s["player"]?["role"]?.DeepClone(),
            ["location"] = s["loc"]?.DeepClone(),
            ["ship"] = s["ship"]?.DeepClone(),
            ["quantum"] = s["qt"]?.DeepClone(),
            ["contract"] = s["contract"]?.DeepClone(),
            ["vitals"] = new JsonObject { ["health"] = s["player"]?["health"]?.DeepClone(), ["o2"] = s["player"]?["o2"]?.DeepClone() },
        };
        return o.ToJsonString();
    }

    [GeneratedRegex(@"[^a-z0-9 ]")] private static partial Regex NonWord();
    [GeneratedRegex(@" (please|now|for me|thanks|thank you|could you|can you|would you|go ahead and|the ship s|ok|okay|hey|uh|um) ")] private static partial Regex Filler();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
}
