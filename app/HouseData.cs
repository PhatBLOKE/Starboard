using System.Text.Json;

namespace SpaceSimPit;

// House readings for the House panel (room temperature, a door, the washing machine...). Home Assistant sends
// them over the tablet connection, so it has to know the 6-digit code. Display only: nothing here reaches the game.
// In:  {"type":"house","items":[{"name":"Living room","value":"21.4 °C","on":true}]}   on is optional
sealed class HouseData
{
    const int MaxItems = 24, MaxText = 60;
    static readonly TimeSpan Fresh = TimeSpan.FromSeconds(150);       // Home Assistant repeats itself every minute
    readonly object gate = new();
    string? json;
    DateTime at;

    /// the last readings, or null once they are too old to trust
    public string? Latest { get { lock (gate) return json != null && DateTime.UtcNow - at < Fresh ? json : null; } }

    /// keeps only what the panel shows, and returns it ready to pass on; null if it makes no sense
    public string? Take(JsonElement m)
    {
        if (!m.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array) return null;
        var list = new List<object>();
        foreach (var i in items.EnumerateArray().Take(MaxItems))
        {
            if (i.ValueKind != JsonValueKind.Object) continue;
            string Text(string k) => i.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! is var s && s.Length > MaxText ? s[..MaxText] : s : "";
            var name = Text("name");
            if (name.Length == 0) continue;
            bool? on = i.TryGetProperty("on", out var o) && o.ValueKind is JsonValueKind.True or JsonValueKind.False ? o.GetBoolean() : null;
            list.Add(new { name, value = Text("value"), on });
        }
        lock (gate) { json = JsonSerializer.Serialize(new { type = "house", items = list }); at = DateTime.UtcNow; return json; }
    }
}
