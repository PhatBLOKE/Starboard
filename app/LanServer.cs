// Optional: lets a tablet or phone on the same Wi-Fi open the touch panel. Off unless turned on in Setup.
// Serves the page files and one WebSocket (/pit) on port 8790. A 6-digit code is needed first;
// nothing goes beyond the home network, and telemetry is only sent to devices that entered the code.
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SpaceSimPit;

sealed class LanServer : IDisposable
{
    public const int Port = 8790;
    readonly string webDir;
    readonly string pin;
    readonly Func<JsonElement, Task<object?>> onMessage;     // page -> app (actions, keys); returns the reply to send back
    readonly Func<IEnumerable<string>> hello;                // messages a new client gets first (status, last frame)
    readonly TcpListener listener;
    readonly CancellationTokenSource cts = new();
    readonly List<Client> clients = new();
    int badTries; DateTime lockedUntil;

    sealed class Client
    {
        public required WebSocket Ws;
        public readonly SemaphoreSlim Gate = new(1, 1);
    }

    public LanServer(string webDir, string pin, Func<JsonElement, Task<object?>> onMessage, Func<IEnumerable<string>> hello, int port = Port)
    {
        this.webDir = Path.GetFullPath(webDir); this.pin = pin; this.onMessage = onMessage; this.hello = hello;
        listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        _ = Task.Run(Accept);
    }

    public static string? LanAddress()
    {
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;
                if (ni.GetIPProperties().GatewayAddresses.Count == 0) continue;
                foreach (var a in ni.GetIPProperties().UnicastAddresses)
                    if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address)) return $"http://{a.Address}:{Port}/";
            }
        }
        catch { }
        return null;
    }

    public void Dispose()
    {
        cts.Cancel();
        try { listener.Stop(); } catch { }
        lock (clients) { foreach (var c in clients) try { c.Ws.Abort(); } catch { } clients.Clear(); }
    }

    /// send a message (JSON text) to every connected tablet; a busy one skips this frame
    public void Broadcast(string json)
    {
        Client[] list; lock (clients) list = clients.ToArray();
        var bytes = Encoding.UTF8.GetBytes(json);
        foreach (var c in list) _ = SendAsync(c, bytes, skipIfBusy: true);
    }

    static async Task SendAsync(Client c, byte[] bytes, bool skipIfBusy)
    {
        if (!await c.Gate.WaitAsync(skipIfBusy ? 0 : 2000)) return;
        try { if (c.Ws.State == WebSocketState.Open) await c.Ws.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None); }
        catch { }
        finally { c.Gate.Release(); }
    }

    async Task Accept()
    {
        while (!cts.IsCancellationRequested)
        {
            TcpClient tcp;
            try { tcp = await listener.AcceptTcpClientAsync(cts.Token); } catch { break; }
            _ = Task.Run(() => Handle(tcp));
        }
    }

    async Task Handle(TcpClient tcp)
    {
        using var _ = tcp;
        tcp.NoDelay = true;
        var stream = tcp.GetStream();
        try
        {
            // request head
            var buf = new byte[8192]; int n = 0;
            using (var to = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
                while (true)
                {
                    int r = await stream.ReadAsync(buf.AsMemory(n), to.Token);
                    if (r == 0) return;
                    n += r;
                    if (Encoding.ASCII.GetString(buf, 0, n).Contains("\r\n\r\n")) break;
                    if (n >= buf.Length) return;
                }
            var head = Encoding.ASCII.GetString(buf, 0, n);
            var lines = head[..head.IndexOf("\r\n\r\n")].Split("\r\n");
            var first = lines[0].Split(' ');
            if (first.Length < 3 || first[0] != "GET") { await Reply(stream, 405, "text/plain", "Only GET"u8.ToArray()); return; }
            var hdr = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in lines.Skip(1)) { int c = l.IndexOf(':'); if (c > 0) hdr[l[..c].Trim()] = l[(c + 1)..].Trim(); }
            var target = first[1];
            var path = Uri.UnescapeDataString(target.Split('?')[0]);
            var query = target.Contains('?') ? System.Web.HttpUtility.ParseQueryString(target[(target.IndexOf('?') + 1)..]) : new();
            bool local = tcp.Client.RemoteEndPoint is IPEndPoint ep && IPAddress.IsLoopback(ep.Address);   // this computer itself needs no code
            bool authed = local || (hdr.TryGetValue("Cookie", out var ck) && ck.Split(';').Any(x => x.Trim() == "pitpin=" + pin)) || Check(query["pin"]);

            if (path == "/login")
            {
                if (Check(query["pin"]))
                    await Reply(stream, 302, "text/plain", [], $"Location: /index.html?touch\r\nSet-Cookie: pitpin={pin}; Path=/; Max-Age=31536000; SameSite=Strict\r\n");
                else await Reply(stream, 200, "text/html; charset=utf-8", PinPage(DateTime.UtcNow < lockedUntil ? "Too many wrong codes: wait a minute." : "That code is not right."));
                return;
            }
            if (!authed) { await Reply(stream, 200, "text/html; charset=utf-8", PinPage("")); return; }
            var cookie = query["pin"] != null ? $"Set-Cookie: pitpin={pin}; Path=/; Max-Age=31536000; SameSite=Strict\r\n" : "";

            if (path == "/pit" && hdr.TryGetValue("Upgrade", out var up) && up.Equals("websocket", StringComparison.OrdinalIgnoreCase) && hdr.TryGetValue("Sec-WebSocket-Key", out var key))
            {
                var accept = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
                await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {accept}\r\n\r\n"));
                await RunSocket(WebSocket.CreateFromStream(stream, new WebSocketCreationOptions { IsServer = true, KeepAliveInterval = TimeSpan.FromSeconds(20) }));
                return;
            }
            if (path == "/") { await Reply(stream, 302, "text/plain", [], "Location: /index.html?touch\r\n" + cookie); return; }

            // a file from the web folder, nothing outside it
            var rel = path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var full = Path.GetFullPath(Path.Combine(webDir, rel));
            if (!full.StartsWith(webDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(full))
            { await Reply(stream, 404, "text/plain", "Not found"u8.ToArray()); return; }
            await Reply(stream, 200, Mime(full), await File.ReadAllBytesAsync(full), cookie + "Cache-Control: no-cache\r\n");
        }
        catch { }
    }

    bool Check(string? tried)
    {
        if (string.IsNullOrEmpty(tried)) return false;
        lock (clients)
        {
            if (DateTime.UtcNow < lockedUntil) return false;
            bool ok = CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(tried.Trim()), Encoding.ASCII.GetBytes(pin));
            if (ok) { badTries = 0; return true; }
            if (++badTries >= 5) { badTries = 0; lockedUntil = DateTime.UtcNow.AddMinutes(1); }
            return false;
        }
    }

    async Task RunSocket(WebSocket ws)
    {
        var c = new Client { Ws = ws };
        lock (clients) clients.Add(c);
        try
        {
            foreach (var m in hello()) await SendAsync(c, Encoding.UTF8.GetBytes(m), false);
            var buf = new byte[16384];
            while (ws.State == WebSocketState.Open && !cts.IsCancellationRequested)
            {
                int n = 0; WebSocketReceiveResult r;
                do
                {
                    r = await ws.ReceiveAsync(new ArraySegment<byte>(buf, n, buf.Length - n), cts.Token);
                    n += r.Count;
                    if (r.MessageType == WebSocketMessageType.Close) return;
                } while (!r.EndOfMessage && n < buf.Length);
                if (!r.EndOfMessage) return;      // too big: not ours
                try
                {
                    using var d = JsonDocument.Parse(buf.AsMemory(0, n));
                    var reply = await onMessage(d.RootElement.Clone());
                    if (reply != null) await SendAsync(c, JsonSerializer.SerializeToUtf8Bytes(reply), false);
                }
                catch (JsonException) { }
            }
        }
        catch { }
        finally { lock (clients) clients.Remove(c); try { ws.Abort(); } catch { } }
    }

    static string Mime(string f) => Path.GetExtension(f).ToLowerInvariant() switch
    {
        ".html" => "text/html; charset=utf-8", ".js" => "text/javascript; charset=utf-8", ".css" => "text/css; charset=utf-8",
        ".json" => "application/json", ".png" => "image/png", ".svg" => "image/svg+xml", ".ico" => "image/x-icon",
        ".mp3" => "audio/mpeg", ".ogg" => "audio/ogg", ".wav" => "audio/wav", ".txt" => "text/plain; charset=utf-8", _ => "application/octet-stream",
    };

    static async Task Reply(NetworkStream s, int code, string type, byte[] body, string extra = "")
    {
        var reason = code switch { 200 => "OK", 302 => "Found", 404 => "Not Found", 405 => "Method Not Allowed", _ => "OK" };
        var h = $"HTTP/1.1 {code} {reason}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\n{extra}X-Content-Type-Options: nosniff\r\nConnection: close\r\n\r\n";
        await s.WriteAsync(Encoding.ASCII.GetBytes(h));
        if (body.Length > 0) await s.WriteAsync(body);
    }

    static byte[] PinPage(string msg) => Encoding.UTF8.GetBytes($$"""
<!DOCTYPE html><html lang="en-GB"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Starboard</title>
<style>body{margin:0;min-height:100vh;display:grid;place-items:center;background:#020b11;color:#cfefff;font:500 20px/1.4 system-ui,sans-serif}
form{display:grid;gap:16px;padding:32px;border:1px solid #1d4a5e;max-width:420px}h1{margin:0;font-size:24px;color:#5fd8ff;letter-spacing:.1em;text-transform:uppercase}
input{font:700 40px/1 ui-monospace,monospace;letter-spacing:.3em;text-align:center;padding:12px;background:#06202d;color:#fff;border:1px solid #5fd8ff;width:100%;box-sizing:border-box}
button{font:700 20px/1 system-ui;padding:18px;background:#5fd8ff;color:#020b11;border:0;text-transform:uppercase;letter-spacing:.1em}p{margin:0;color:#8fb4c4}.e{color:#ff8a7a}</style></head>
<body><form action="/login" method="get"><h1>Starboard</h1><p>Type the code shown in Setup on the PC (Screen and data).</p>
<input name="pin" inputmode="numeric" autocomplete="off" maxlength="6" required autofocus><button>Open the panel</button><p class="e">{{WebUtility.HtmlEncode(msg)}}</p></form></body></html>
""");
}
