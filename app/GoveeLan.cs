using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace SpaceSimPit;

// Govee lights over their local "LAN Control" API: UDP on the home network, no cloud account.
// Each light needs LAN Control switched on in the Govee Home app (device > cog > LAN Control).
// Scan: multicast to 239.255.255.250:4001, replies arrive on port 4002. Commands go to <light ip>:4003.
static class GoveeLan
{
    public record Light(string Ip, string Sku, string Device);

    static readonly ConcurrentDictionary<string, Light> found = new();
    static readonly object gate = new();
    static CancellationTokenSource? effect;

    public static IReadOnlyCollection<Light> Found => found.Values.ToList();

    public static async Task<List<Light>> Scan(int ms = 2500)
    {
        using var rx = new UdpClient();
        rx.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        rx.Client.Bind(new IPEndPoint(IPAddress.Any, 4002));
        var msg = Encoding.UTF8.GetBytes("{\"msg\":{\"cmd\":\"scan\",\"data\":{\"account_topic\":\"reserve\"}}}");
        using (var tx = new UdpClient()) { tx.Send(msg, msg.Length, new IPEndPoint(IPAddress.Parse("239.255.255.250"), 4001)); }
        var until = DateTime.UtcNow.AddMilliseconds(ms);
        var list = new Dictionary<string, Light>();
        while (DateTime.UtcNow < until)
        {
            var wait = rx.ReceiveAsync();
            var done = await Task.WhenAny(wait, Task.Delay(until - DateTime.UtcNow));
            if (done != wait) break;
            try
            {
                using var j = JsonDocument.Parse(wait.Result.Buffer);
                var d = j.RootElement.GetProperty("msg").GetProperty("data");
                var ip = d.TryGetProperty("ip", out var a) ? a.GetString() ?? "" : wait.Result.RemoteEndPoint.Address.ToString();
                if (ip == "") continue;
                var l = new Light(ip, d.TryGetProperty("sku", out var s) ? s.GetString() ?? "" : "", d.TryGetProperty("device", out var v) ? v.GetString() ?? "" : "");
                list[ip] = l; found[ip] = l;
            }
            catch { }
        }
        return list.Values.ToList();
    }

    static void Send(string ip, string cmd, object data)
    {
        try
        {
            var b = JsonSerializer.SerializeToUtf8Bytes(new { msg = new { cmd, data } });
            using var u = new UdpClient();
            u.Send(b, b.Length, new IPEndPoint(IPAddress.Parse(ip), 4003));
        }
        catch { }
    }

    // state: { on, r, g, b, bri (1-100), pulse (0 = steady, n = flash n times) }
    public static async Task Apply(IEnumerable<string> ips, JsonElement st)
    {
        var list = ips.Where(i => IPAddress.TryParse(i, out _)).Distinct().ToList();
        if (list.Count == 0)
        {
            if (found.IsEmpty) await Scan();
            list = found.Keys.ToList();
        }
        if (list.Count == 0) return;
        int I(string k, int d) => st.TryGetProperty(k, out var x) && x.TryGetInt32(out var n) ? n : d;
        bool on = !st.TryGetProperty("on", out var o) || o.ValueKind != JsonValueKind.False;
        int r = I("r", 255), g = I("g", 255), b = I("b", 255), bri = Math.Clamp(I("bri", 60), 1, 100), pulse = Math.Clamp(I("pulse", 0), 0, 10);

        CancellationTokenSource cts;
        lock (gate) { effect?.Cancel(); effect = cts = new CancellationTokenSource(); }
        foreach (var ip in list)
        {
            Send(ip, "turn", new { value = on ? 1 : 0 });
            if (!on) continue;
            Send(ip, "colorwc", new { color = new { r, g, b }, colorTemInKelvin = 0 });
            Send(ip, "brightness", new { value = bri });
        }
        // a short flash for hits and missiles, then settle on the colour (Govee has no built-in alert effect over LAN)
        for (int i = 0; i < pulse && on && !cts.IsCancellationRequested; i++)
        {
            try { await Task.Delay(220, cts.Token); } catch { return; }
            foreach (var ip in list) Send(ip, "brightness", new { value = Math.Max(1, bri / 5) });
            try { await Task.Delay(220, cts.Token); } catch { return; }
            foreach (var ip in list) Send(ip, "brightness", new { value = bri });
        }
    }
}
