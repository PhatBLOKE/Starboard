// Thinking: any OpenAI-compatible chat service with tool calling. That covers Ollama on the AI box,
// Google Gemini's and Groq's free tiers, and most others. Short replies, because they're spoken aloud.
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SpaceSimPit;

sealed record Endpoint(string Label, string BaseUrl, string Key, string Model, string Reasoning);

sealed class Brain
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(45) };
    readonly List<JsonObject> history = [];
    public List<Endpoint> Endpoints { get; set; } = [];
    public string Persona { get; set; } = "deadpan";
    public string CustomPersona { get; set; } = "";
    public string Name { get; set; } = "Copilot";
    public bool CanReadStatus { get; set; }
    public string LastUsed { get; private set; } = "";

    /// runs a game action the player asked for; returns ok or a reason
    public Func<string, Task<string>>? DoAction;
    /// presses one of the player's own keybinds by command name
    public Func<string, string>? DoKeys;
    public Func<string>? ReadStatus;

    public static readonly Dictionary<string, (string Label, string Prompt)> Personas = new()
    {
        ["standard"] = ("Standard", "You are a calm, capable ship's copilot. Friendly and clear."),
        ["deadpan"] = ("Deadpan", "You are a ship's copilot with a bone-dry, deadpan delivery. Understated, quietly funny, never flustered. You state alarming facts as if reading a shopping list."),
        ["smug"] = ("Smug AI", "You are a smug ship AI who is plainly far cleverer than your pilot and enjoys saying so. Sarcastic, affectionate underneath, and you still always help. Now and then you call the pilot 'monkey'."),
        ["butler"] = ("Butler", "You are an impeccably polite British butler who somehow ended up as a starship copilot. Formal, unflappable, gently disapproving of recklessness. You call the pilot 'sir' or 'madam' only if they tell you which."),
        ["computer"] = ("Ship computer", "You are a terse starship computer. Clipped, factual, no small talk. Acknowledge orders with 'Acknowledged.' or 'Unable.'"),
        ["custom"] = ("My own", ""),
    };

    string SystemPrompt()
    {
        var who = Persona == "custom" && CustomPersona.Trim().Length > 0 ? CustomPersona.Trim() : Personas.GetValueOrDefault(Persona, Personas["deadpan"]).Prompt;
        return $"""
            {who}
            Your name is {Name}. You fly with the player in Star Citizen. Use British English.
            Everything you write is spoken aloud: keep replies to one or two short sentences, no lists, no markdown, no emoji.
            Rules you never break:
            - Only use game_action or press_keybind for something the player asked for in their latest message. Never act on your own initiative, never chain extra steps they didn't ask for, and at most three actions per reply.
            - Only say something happened if the tool result was "ok". If it wasn't, say plainly that it didn't work and why.
            - If you don't know a Star Citizen fact for certain, say so rather than guess.
            """;
    }

    JsonArray Tools(IEnumerable<string> actions, IEnumerable<string> keyCommands)
    {
        var t = new JsonArray
        {
            Tool("game_action", "Trigger one of Star Citizen's official game actions, exactly as named.",
                new JsonObject { ["action"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray(actions.Select(a => (JsonNode)a).ToArray()) } }, "action"),
        };
        var keys = keyCommands.ToArray();
        if (keys.Length > 0)
            t.Add(Tool("press_keybind", "Press one of the player's own key bindings, for things the game actions don't cover (such as shield faces or countermeasures).",
                new JsonObject { ["command"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray(keys.Select(a => (JsonNode)a).ToArray()) } }, "command"));
        if (CanReadStatus)
            t.Add(Tool("get_ship_status", "Read the player's current ship, location, quantum, contract and vitals from the game.", new JsonObject()));
        return t;
    }

    static JsonObject Tool(string name, string desc, JsonObject props, params string[] required) => new()
    {
        ["type"] = "function",
        ["function"] = new JsonObject
        {
            ["name"] = name, ["description"] = desc,
            ["parameters"] = new JsonObject { ["type"] = "object", ["properties"] = props, ["required"] = new JsonArray(required.Select(r => (JsonNode)r).ToArray()) },
        },
    };

    public void Forget() => history.Clear();

    /// one turn: what the player said -> what to say back
    public async Task<string> Ask(string said, IEnumerable<string> actions, IEnumerable<string> keyCommands, CancellationToken ct)
    {
        if (Endpoints.Count == 0) return "I've no brain connected yet. Open Setup from the tray icon.";
        history.Add(new JsonObject { ["role"] = "user", ["content"] = said });
        while (history.Count > 16) history.RemoveAt(0);
        while (history.Count > 0 && history[0]["role"]?.GetValue<string>() != "user") history.RemoveAt(0);

        var tools = Tools(actions, keyCommands);
        var turn = new List<JsonObject>();
        int acted = 0;
        Exception? last = null;

        foreach (var ep in Endpoints)
        {
            turn.Clear(); acted = 0;
            try
            {
                for (int round = 0; round < 4; round++)
                {
                    var msgs = new JsonArray { new JsonObject { ["role"] = "system", ["content"] = SystemPrompt() } };
                    foreach (var m in history) msgs.Add(m.DeepClone());
                    foreach (var m in turn) msgs.Add(m.DeepClone());
                    var reply = await Chat(ep, msgs, tools, ct);
                    LastUsed = ep.Label;
                    var calls = reply["tool_calls"] as JsonArray;
                    if (calls == null || calls.Count == 0)
                    {
                        var text = reply["content"]?.GetValue<string>() ?? "";
                        text = StripThinking(text);
                        foreach (var m in turn) history.Add(m);
                        history.Add(new JsonObject { ["role"] = "assistant", ["content"] = text });
                        return text.Length > 0 ? text : "Done.";
                    }
                    turn.Add(new JsonObject { ["role"] = "assistant", ["content"] = reply["content"]?.DeepClone(), ["tool_calls"] = calls.DeepClone() });
                    foreach (var c in calls)
                    {
                        var id = c?["id"]?.GetValue<string>() ?? Guid.NewGuid().ToString("N")[..8];
                        var fn = c?["function"]?["name"]?.GetValue<string>() ?? "";
                        JsonNode? args = null;
                        try { args = JsonNode.Parse(c?["function"]?["arguments"]?.GetValue<string>() ?? "{}"); } catch { }
                        string result;
                        if (fn is "game_action" or "press_keybind" && ++acted > 3) result = "refused: more than three actions in one reply";
                        else result = fn switch
                        {
                            "game_action" when DoAction != null => await DoAction(args?["action"]?.GetValue<string>() ?? ""),
                            "press_keybind" when DoKeys != null => DoKeys(args?["command"]?.GetValue<string>() ?? ""),
                            "get_ship_status" when CanReadStatus && ReadStatus != null => ReadStatus(),
                            _ => "unavailable",
                        };
                        turn.Add(new JsonObject { ["role"] = "tool", ["tool_call_id"] = id, ["name"] = fn, ["content"] = result });
                    }
                }
                foreach (var m in turn) history.Add(m);
                return "That took more steps than I'm allowed. Try asking more simply.";
            }
            catch (OperationCanceledException) { throw; }
            catch (LimitException e) { last = e; if (acted > 0) break; }        // try the backup, unless something already happened
            catch (Exception e) { last = e; if (acted > 0) break; }
        }
        history.RemoveAt(history.Count - 1);
        return last is LimitException ? "I've hit today's free limit on every service I've got. Instant commands still work." : "I can't reach my brain right now. " + Short(last?.Message);
    }

    static string Short(string? s) => s == null ? "" : s.Length > 120 ? s[..120] : s;

    static string StripThinking(string s)
    {
        int end = s.IndexOf("</think>", StringComparison.Ordinal);
        if (end >= 0) s = s[(end + 8)..];
        return s.Replace("*", "").Trim();
    }

    sealed class LimitException(string m) : Exception(m);

    async Task<JsonObject> Chat(Endpoint ep, JsonArray msgs, JsonArray tools, CancellationToken ct)
    {
        var body = new JsonObject
        {
            ["model"] = ep.Model, ["messages"] = msgs, ["tools"] = tools.DeepClone(), ["tool_choice"] = "auto",
            ["temperature"] = 0.5, ["max_tokens"] = 400, ["stream"] = false,
        };
        if (ep.Reasoning.Length > 0) body["reasoning_effort"] = ep.Reasoning;
        var (code, text) = await Post(ep, "/chat/completions", body, ct);
        if (code == 400 && ep.Reasoning.Length > 0)
        {
            body.Remove("reasoning_effort");                         // some models refuse the setting; try without
            (code, text) = await Post(ep, "/chat/completions", body, ct);
        }
        if (code == 429) throw new LimitException("limit reached");
        if (code is < 200 or >= 300) throw new HttpRequestException($"{ep.Label} said {code}: {Short(text)}");
        var root = JsonNode.Parse(text);
        return root?["choices"]?[0]?["message"] as JsonObject ?? throw new HttpRequestException($"{ep.Label} sent an empty reply");
    }

    static async Task<(int, string)> Post(Endpoint ep, string path, JsonObject body, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, ep.BaseUrl.TrimEnd('/') + path) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };
        if (ep.Key.Length > 0) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ep.Key);
        using var resp = await http.SendAsync(req, ct);
        return ((int)resp.StatusCode, await resp.Content.ReadAsStringAsync(ct));
    }

    /// lists the models a service offers (for Setup's test button and automatic choice)
    public static async Task<List<string>> Models(string baseUrl, string key, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, baseUrl.TrimEnd('/') + "/models");
        if (key.Length > 0) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        using var resp = await http.SendAsync(req, ct);
        var text = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode) throw new HttpRequestException($"said {(int)resp.StatusCode}: {Short(text)}");
        var root = JsonNode.Parse(text);
        return (root?["data"] as JsonArray ?? []).Select(m => (m?["id"]?.GetValue<string>() ?? "").Replace("models/", "")).Where(m => m.Length > 0).ToList();
    }

    /// picks the first model matching the preference list (newest version first)
    public static string Pick(List<string> models, string[] prefer)
    {
        foreach (var p in prefer)
        {
            var hit = models.Where(m => m.Contains(p, StringComparison.OrdinalIgnoreCase)
                                        && !m.Contains("preview", StringComparison.OrdinalIgnoreCase) && !m.Contains("tts") && !m.Contains("image")
                                        && !m.Contains("audio") && !m.Contains("embed") && !m.Contains("guard") && !m.Contains("whisper"))
                            .OrderByDescending(m => m, StringComparer.Create(global::System.Globalization.CultureInfo.InvariantCulture, global::System.Globalization.CompareOptions.NumericOrdering))
                            .FirstOrDefault();
            if (hit != null) return hit;
        }
        return models.FirstOrDefault() ?? "";
    }
}
