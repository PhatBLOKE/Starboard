// Everything the player sets in Setup, kept in %LOCALAPPDATA%\SCVoiceCopilot\settings.json.
// API keys are encrypted for this Windows user (DPAPI) and never written in plain text.
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SpaceSimPit;

sealed class Settings
{
    // ---- which free route: "box" (your own AI box) or "api" (free API key)
    public string Route { get; set; } = "";               // "" until the first Setup is finished

    // AI box
    public string BoxHost { get; set; } = "";             // e.g. 192.168.1.50 or aibox.local
    public string BoxModel { get; set; } = "";            // Ollama model, "" = pick the best installed
    public string BoxSttModel { get; set; } = "Systran/faster-whisper-small.en";
    public string BoxVoice { get; set; } = "bm_george";   // Kokoro voice on the box
    public bool BoxUsesSpeech { get; set; } = true;       // speech recognition on the box (else on this PC)
    public bool BoxUsesVoice { get; set; } = true;        // voice on the box (else Windows voices)
    public bool ShareShipStatus { get; set; } = true;     // box route only: the AI may read your ship status

    // free API
    public string ApiProvider { get; set; } = "gemini";   // gemini | groq | custom
    public string ApiKeyProtected { get; set; } = "";     // DPAPI, base64
    public string ApiBackupProvider { get; set; } = "";   // used when the first one says "limit reached"
    public string ApiBackupKeyProtected { get; set; } = "";
    public string CustomBaseUrl { get; set; } = "";
    public string CustomModel { get; set; } = "";
    public string ApiModel { get; set; } = "";            // "" = pick automatically

    // speech on this PC
    public string LocalWhisperModel { get; set; } = "base.en";   // base.en | small.en
    public int MicDevice { get; set; } = 0;                       // WaveIn device number

    // talking
    public string TalkMode { get; set; } = "ptt";         // ptt | voice
    public string PttKey { get; set; } = "";              // e.g. "RControlKey", "XButton1" or "Joy1:Button5"
    public string Name { get; set; } = "Copilot";         // what you call it; also the wake word
    public bool NeedName { get; set; } = true;            // voice mode: only act when you start with the name
    public int VoiceSensitivity { get; set; } = 50;       // 0..100

    // voice out
    public string WindowsVoice { get; set; } = "";        // "" = Windows default
    public int VoiceRate { get; set; } = 0;               // -5..5
    public int VoiceVolume { get; set; } = 90;            // 0..100
    public bool Beeps { get; set; } = true;

    // personality
    public string Persona { get; set; } = "deadpan";      // standard | deadpan | smug | butler | computer | custom
    public string CustomPersona { get; set; } = "";

    // game
    public string Passphrase { get; set; } = "";          // "" = read it from the game's settings
    public bool GameActions { get; set; } = true;

    // ------------------------------------------------------------------ storage
    [JsonIgnore] public static string Folder { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SCVoiceCopilot");
    static string FilePath => Path.Combine(Folder, "settings.json");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static Settings Load()
    {
        try { if (File.Exists(FilePath)) return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); }
        catch { }
        return new();
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
        File.Move(tmp, FilePath, true);
    }

    [JsonIgnore] public string ApiKey { get => Unprotect(ApiKeyProtected); set => ApiKeyProtected = Protect(value); }
    [JsonIgnore] public string ApiBackupKey { get => Unprotect(ApiBackupKeyProtected); set => ApiBackupKeyProtected = Protect(value); }

    static readonly byte[] Salt = Encoding.UTF8.GetBytes("SCVoiceCopilot");
    static string Protect(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), Salt, DataProtectionScope.CurrentUser));
    }
    static string Unprotect(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s), Salt, DataProtectionScope.CurrentUser)); }
        catch { return ""; }
    }

    // ------------------------------------------------------------------ routes
    public static readonly Dictionary<string, (string Name, string BaseUrl, string KeyPage, string[] Prefer)> Providers = new()
    {
        // Prefer: model names tried in order; the first one the provider lists is used
        ["gemini"] = ("Google Gemini (free tier)", "https://generativelanguage.googleapis.com/v1beta/openai", "https://aistudio.google.com/apikey",
                      ["flash-lite", "flash"]),
        ["groq"] = ("Groq (free tier)", "https://api.groq.com/openai/v1", "https://console.groq.com/keys",
                    ["gpt-oss-20b", "qwen", "gpt-oss-120b", "llama"]),
        ["custom"] = ("Other (OpenAI-compatible)", "", "", []),
    };

    public string BoxBase(int port) => $"http://{BoxHost.Trim()}:{port}/v1";
}
