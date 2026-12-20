// Microphone in: 16 kHz mono 16-bit. Cuts what you say into one clip per sentence, either while the
// push-to-talk button is held or, in voice mode, by listening for speech above the room's noise.
using NAudio.Wave;

namespace SpaceSimPit;

sealed class AudioIn : IDisposable
{
    public const int Rate = 16000;
    const int FrameMs = 30;
    const int FrameBytes = Rate * 2 * FrameMs / 1000;   // 960

    readonly WaveInEvent wave;
    readonly object gate = new();
    readonly MemoryStream clip = new();
    readonly Queue<byte[]> preRoll = new();
    bool recording;
    bool pttHeld;
    int silentFrames, loudFrames, clipFrames;
    double noiseDb = -60;
    byte[] pending = [];

    public string Mode { get; set; } = "ptt";      // ptt | voice
    public int Sensitivity { get; set; } = 50;      // 0..100
    public bool Muted { get; set; }                 // while the copilot is talking (voice mode would hear itself)

    /// one finished clip of 16 kHz mono PCM16
    public event Action<byte[]>? Clip;
    /// 0..1 input level, for the Setup meter
    public event Action<double>? Level;
    public event Action<bool>? ListeningChanged;

    public AudioIn(int device)
    {
        wave = new WaveInEvent { DeviceNumber = device, WaveFormat = new WaveFormat(Rate, 16, 1), BufferMilliseconds = FrameMs, NumberOfBuffers = 4 };
        wave.DataAvailable += (_, e) => OnData(e.Buffer, e.BytesRecorded);
        wave.StartRecording();
    }

    public static List<string> Devices()
    {
        var l = new List<string>();
        for (int i = 0; i < WaveInEvent.DeviceCount; i++) l.Add(WaveInEvent.GetCapabilities(i).ProductName);
        return l;
    }

    public void Dispose() { try { wave.StopRecording(); } catch { } wave.Dispose(); }

    /// push-to-talk button went down / up
    public void Ptt(bool down)
    {
        lock (gate)
        {
            if (Mode != "ptt" || down == pttHeld) return;
            pttHeld = down;
            if (down) { if (recording) tailFrames = -1; else Start(); }
            else tailFrames = 7;   // keep ~200 ms after release so the last word isn't clipped
        }
    }
    int tailFrames = -1;

    void Start()
    {
        recording = true; tailFrames = -1; clip.SetLength(0); clipFrames = 0; silentFrames = 0;
        foreach (var f in preRoll) clip.Write(f);   // a little audio from before the start, so the first sound isn't lost
        ListeningChanged?.Invoke(true);
    }

    void Finish()
    {
        recording = false;
        ListeningChanged?.Invoke(false);
        var pcm = clip.ToArray();
        clip.SetLength(0);
        if (pcm.Length >= Rate * 2 * 3 / 10) Clip?.Invoke(pcm);   // under 0.3 s is a click, not a word
    }

    void OnData(byte[] buf, int n)
    {
        // regroup into exact 30 ms frames
        var all = new byte[pending.Length + n];
        Buffer.BlockCopy(pending, 0, all, 0, pending.Length);
        Buffer.BlockCopy(buf, 0, all, pending.Length, n);
        int off = 0;
        while (all.Length - off >= FrameBytes)
        {
            var frame = new byte[FrameBytes];
            Buffer.BlockCopy(all, off, frame, 0, FrameBytes);
            off += FrameBytes;
            lock (gate) Frame(frame);
        }
        pending = all[off..];
    }

    void Frame(byte[] f)
    {
        double sum = 0;
        for (int i = 0; i < f.Length; i += 2) { double s = (short)(f[i] | f[i + 1] << 8) / 32768.0; sum += s * s; }
        double rms = Math.Sqrt(sum / (f.Length / 2));
        double db = 20 * Math.Log10(rms + 1e-9);
        Level?.Invoke(Math.Clamp((db + 60) / 60, 0, 1));

        preRoll.Enqueue(f);
        while (preRoll.Count > 10) preRoll.Dequeue();   // 300 ms

        if (Mode == "ptt")
        {
            if (!recording) return;
            clip.Write(f); clipFrames++;
            if (tailFrames >= 0 && --tailFrames < 0) Finish();
            else if (clipFrames > 30_000 / FrameMs) { pttHeld = false; tailFrames = -1; Finish(); }   // 30 s cap
            return;
        }

        // voice mode: speech = clearly louder than the room's background noise
        if (Muted) { if (recording) { recording = false; clip.SetLength(0); ListeningChanged?.Invoke(false); } return; }
        double margin = 18 - Sensitivity / 100.0 * 12;   // 18 dB (deaf) .. 6 dB (keen)
        bool loud = db > noiseDb + margin && db > -50;
        if (!recording)
        {
            // background noise follows quiet frames quickly and loud ones slowly
            noiseDb = loud ? noiseDb + 0.02 * (db - noiseDb) : noiseDb + 0.1 * (db - noiseDb);
            loudFrames = loud ? loudFrames + 1 : 0;
            if (loudFrames >= 3) Start();
            return;
        }
        clip.Write(f); clipFrames++;
        silentFrames = loud ? 0 : silentFrames + 1;
        if (silentFrames * FrameMs >= 800 || clipFrames * FrameMs >= 15_000) { loudFrames = 0; Finish(); }
    }

    /// wraps PCM in a WAV header
    public static byte[] Wav(byte[] pcm, int rate = Rate)
    {
        using var ms = new MemoryStream();
        using (var w = new WaveFileWriter(ms, new WaveFormat(rate, 16, 1))) w.Write(pcm, 0, pcm.Length);
        return ms.ToArray();
    }
}
