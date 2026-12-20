// Talking back: Windows' own voices (free, offline) or Kokoro voices on the AI box.
// One thing is said at a time; a new reply cuts off an old one.
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Windows.Media.SpeechSynthesis;

namespace SpaceSimPit;

sealed class Voice : IDisposable
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(30) };
    readonly SemaphoreSlim gate = new(1, 1);
    WaveOutEvent? output;
    CancellationTokenSource? current;

    public string Engine { get; set; } = "windows";     // windows | box
    public string WindowsVoice { get; set; } = "";
    public int Rate { get; set; }                        // -5..5
    public float Volume { get; set; } = 0.9f;
    public string BoxBase { get; set; } = "";            // http://host:8000/v1
    public string BoxVoice { get; set; } = "bm_george";

    public event Action<bool>? Speaking;

    public static List<string> WindowsVoices()
    {
        try { return SpeechSynthesizer.AllVoices.Where(v => v.Language.StartsWith("en", StringComparison.OrdinalIgnoreCase)).Select(v => v.DisplayName).ToList(); }
        catch { return []; }
    }

    public static readonly string[] KokoroVoices =
    [
        "bm_george", "bm_lewis", "bm_daniel", "bm_fable", "bf_emma", "bf_isabella", "bf_alice", "bf_lily",
        "am_adam", "am_michael", "am_onyx", "am_echo", "af_heart", "af_bella", "af_nicole", "af_sky",
    ];

    public async Task Say(string text)
    {
        text = text.Trim();
        if (text.Length == 0) return;
        current?.Cancel();
        var cts = current = new CancellationTokenSource();
        await gate.WaitAsync();
        try
        {
            if (cts.IsCancellationRequested) return;
            byte[] wav;
            try { wav = Engine == "box" && BoxBase.Length > 0 ? await BoxWav(text, cts.Token) : await WindowsWav(text); }
            catch when (Engine == "box") { wav = await WindowsWav(text); }   // box unreachable: still answer
            if (cts.IsCancellationRequested) return;
            await Play(wav, cts.Token);
        }
        catch (OperationCanceledException) { }
        finally { gate.Release(); }
    }

    public void Stop() { current?.Cancel(); output?.Stop(); }

    async Task<byte[]> WindowsWav(string text)
    {
        using var synth = new SpeechSynthesizer();
        if (WindowsVoice.Length > 0)
        {
            var v = SpeechSynthesizer.AllVoices.FirstOrDefault(x => x.DisplayName == WindowsVoice);
            if (v != null) synth.Voice = v;
        }
        synth.Options.SpeakingRate = Math.Pow(1.15, Rate);   // 0.5..6 allowed; -5..5 maps to about 0.5..2
        using var stream = await synth.SynthesizeTextToStreamAsync(text);
        var bytes = new byte[stream.Size];
        using var reader = new Windows.Storage.Streams.DataReader(stream.GetInputStreamAt(0));
        await reader.LoadAsync((uint)stream.Size);
        reader.ReadBytes(bytes);
        return bytes;
    }

    async Task<byte[]> BoxWav(string text, CancellationToken ct)
    {
        var body = JsonSerializer.Serialize(new { model = "speaches-ai/Kokoro-82M-v1.0-ONNX", voice = BoxVoice, input = text, response_format = "wav", speed = Math.Pow(1.1, Rate) });
        using var req = new HttpRequestMessage(HttpMethod.Post, BoxBase.TrimEnd('/') + "/audio/speech") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        using var resp = await http.SendAsync(req, ct);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadAsByteArrayAsync(ct);
    }

    async Task Play(byte[] wav, CancellationToken ct)
    {
        using var ms = new MemoryStream(wav);
        using var reader = new WaveFileReader(ms);
        var done = new TaskCompletionSource();
        output?.Dispose();
        output = new WaveOutEvent();
        var vol = new VolumeSampleProvider(reader.ToSampleProvider()) { Volume = Volume };
        output.Init(vol);
        output.PlaybackStopped += (_, _) => done.TrySetResult();
        Speaking?.Invoke(true);
        try
        {
            output.Play();
            using (ct.Register(() => output.Stop())) await done.Task;
        }
        finally { Speaking?.Invoke(false); }
    }

    /// short tones: listening, heard, error
    public void Beep(string kind)
    {
        var (f1, f2, ms) = kind switch { "on" => (880, 1320, 60), "off" => (1320, 880, 60), _ => (300, 220, 140) };
        Task.Run(() =>
        {
            try
            {
                var a = new SignalGenerator(22050, 1) { Frequency = f1, Gain = 0.12 * Volume, Type = SignalGeneratorType.Sin }.Take(TimeSpan.FromMilliseconds(ms));
                var b = new SignalGenerator(22050, 1) { Frequency = f2, Gain = 0.12 * Volume, Type = SignalGeneratorType.Sin }.Take(TimeSpan.FromMilliseconds(ms));
                using var o = new WaveOutEvent();
                o.Init(new ConcatenatingSampleProvider([a, b]));
                o.Play();
                while (o.PlaybackState == PlaybackState.Playing) Thread.Sleep(10);
            }
            catch { }
        });
    }

    public void Dispose() { current?.Cancel(); output?.Dispose(); }
}
