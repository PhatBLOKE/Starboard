// Hearing: turns a clip of your voice into text.
//  - On this PC: whisper.cpp (Whisper.net) on the CPU. Free, offline, no limits. The model downloads once.
//  - On the AI box, or any OpenAI-compatible service: POST /audio/transcriptions.
using System.Net.Http.Headers;
using System.Text.Json;
using Whisper.net;

namespace SpaceSimPit;

interface IHearing : IDisposable
{
    Task<string> Transcribe(byte[] pcm16k, CancellationToken ct);
}

/// Words Star Citizen players say that a general speech model gets wrong. Fed to the model as a hint.
static class Vocab
{
    public const string Hint =
        "Star Citizen. Quantum drive, quantum travel, gear down, gear up, decoupled, coupled, G-safe, ESP, IFCS, VTOL, " +
        "shields, weapons, thrusters, power plant, coolers, mobiGlas, starmap, ATC, hangar, landing pad, armistice, CrimeStat, " +
        "aUEC, Stanton, Pyro, Nyx, Hurston, Crusader, ArcCorp, microTech, Lorville, Orison, Area18, New Babbage, Port Olisar, " +
        "Grim HEX, Everus Harbor, Seraphim Station, Baijini Point, Port Tressler, Daymar, Yela, Cellin, Aberdeen, Arial, Magda, Ita, " +
        "Calliope, Clio, Euterpe, Lyria, Wala, Hurston Dynamics, Drake, Aegis, Anvil, RSI, MISC, Crusader Industries, Origin, Argo, " +
        "Cutlass, Gladius, Avenger, Constellation, Carrack, Prospector, Vulture, Reclaimer, Hornet, Arrow, Cutter, Polaris, Hercules.";
}

sealed class LocalHearing : IHearing
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromMinutes(30) };
    readonly string modelName;
    WhisperFactory? factory;
    readonly SemaphoreSlim gate = new(1, 1);

    public LocalHearing(string model) { modelName = model is "small.en" or "base.en" or "tiny.en" ? model : "base.en"; }

    public static string ModelPath(string model) => Path.Combine(Settings.Folder, "models", $"ggml-{model}.bin");

    /// downloads the speech model the first time (base.en about 148 MB, small.en about 488 MB)
    public static async Task Download(string model, IProgress<double>? progress, CancellationToken ct)
    {
        var path = ModelPath(model);
        if (File.Exists(path) && new FileInfo(path).Length > 10_000_000) return;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var url = $"https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-{model}.bin";
        using var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        long total = resp.Content.Headers.ContentLength ?? 0, got = 0;
        var tmp = path + ".part";
        await using (var src = await resp.Content.ReadAsStreamAsync(ct))
        await using (var dst = File.Create(tmp))
        {
            var buf = new byte[1 << 16];
            int n;
            while ((n = await src.ReadAsync(buf, ct)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                got += n;
                if (total > 0) progress?.Report((double)got / total);
            }
        }
        File.Move(tmp, path, true);
    }

    public async Task<string> Transcribe(byte[] pcm, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (factory == null)
            {
                await Download(modelName, null, ct);
                factory = WhisperFactory.FromPath(ModelPath(modelName));
            }
            // a few threads only: the game needs the rest of the CPU
            int threads = Math.Clamp(Environment.ProcessorCount / 4, 2, 6);
            await using var proc = factory.CreateBuilder().WithLanguage("en").WithPrompt(Vocab.Hint).WithThreads(threads).WithNoContext().Build();
            using var wav = new MemoryStream(AudioIn.Wav(pcm));
            var text = new System.Text.StringBuilder();
            await foreach (var seg in proc.ProcessAsync(wav, ct)) text.Append(seg.Text);
            return Clean(text.ToString());
        }
        finally { gate.Release(); }
    }

    /// Whisper writes these when it hears nothing useful
    internal static string Clean(string s)
    {
        s = s.Trim();
        if (s.StartsWith('[') || s.StartsWith('(')) return "";
        if (s is "you" or "You" or "Thank you." or "Thanks for watching!" or ".") return "";
        return s;
    }

    public void Dispose() { factory?.Dispose(); }
}

sealed class RemoteHearing(string baseUrl, string model, string apiKey) : IHearing
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(30) };

    public async Task<string> Transcribe(byte[] pcm, CancellationToken ct)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(AudioIn.Wav(pcm));
        file.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        form.Add(file, "file", "clip.wav");
        form.Add(new StringContent(model), "model");
        form.Add(new StringContent("en"), "language");
        form.Add(new StringContent(Vocab.Hint), "prompt");
        form.Add(new StringContent("json"), "response_format");
        using var req = new HttpRequestMessage(HttpMethod.Post, baseUrl.TrimEnd('/') + "/audio/transcriptions") { Content = form };
        if (!string.IsNullOrEmpty(apiKey)) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        using var resp = await http.SendAsync(req, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode) throw new HttpRequestException($"speech service said {(int)resp.StatusCode}: {Trim(body)}");
        using var doc = JsonDocument.Parse(body);
        return LocalHearing.Clean(doc.RootElement.TryGetProperty("text", out var t) ? t.GetString() ?? "" : "");
    }

    static string Trim(string s) => s.Length > 200 ? s[..200] : s;
    public void Dispose() { }
}
