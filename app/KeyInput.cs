// Presses one of the player's own Star Citizen key bindings, once, when they tap something the game's
// action list doesn't cover (shield faces, power balance). Only ever one press per tap, and only while
// Star Citizen is the window in front, so a stray tap can't type into anything else.
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SpaceSimPit;

static class KeyInput
{
    // KeyboardEvent.code -> (scan code, extended)
    static readonly Dictionary<string, (ushort sc, bool ext)> Codes = Build();
    static Dictionary<string, (ushort, bool)> Build()
    {
        var d = new Dictionary<string, (ushort, bool)>(StringComparer.OrdinalIgnoreCase);
        void A(string k, ushort sc, bool ext = false) => d[k] = (sc, ext);
        string row1 = "QWERTYUIOP", row2 = "ASDFGHJKL", row3 = "ZXCVBNM";
        for (int i = 0; i < row1.Length; i++) A("Key" + row1[i], (ushort)(0x10 + i));
        for (int i = 0; i < row2.Length; i++) A("Key" + row2[i], (ushort)(0x1E + i));
        for (int i = 0; i < row3.Length; i++) A("Key" + row3[i], (ushort)(0x2C + i));
        for (int i = 1; i <= 9; i++) A("Digit" + i, (ushort)(0x01 + i));
        A("Digit0", 0x0B); A("Minus", 0x0C); A("Equal", 0x0D); A("Backspace", 0x0E); A("Tab", 0x0F);
        A("BracketLeft", 0x1A); A("BracketRight", 0x1B); A("Enter", 0x1C); A("Semicolon", 0x27); A("Quote", 0x28); A("Backquote", 0x29);
        A("Backslash", 0x2B); A("Comma", 0x33); A("Period", 0x34); A("Slash", 0x35); A("Space", 0x39); A("Escape", 0x01); A("IntlBackslash", 0x56);
        for (int i = 1; i <= 10; i++) A("F" + i, (ushort)(0x3A + i));
        A("F11", 0x57); A("F12", 0x58);
        ushort[] np = [0x52, 0x4F, 0x50, 0x51, 0x4B, 0x4C, 0x4D, 0x47, 0x48, 0x49];
        for (int i = 0; i <= 9; i++) A("Numpad" + i, np[i]);
        A("NumpadDecimal", 0x53); A("NumpadAdd", 0x4E); A("NumpadSubtract", 0x4A); A("NumpadMultiply", 0x37); A("NumpadDivide", 0x35, true); A("NumpadEnter", 0x1C, true);
        A("ArrowUp", 0x48, true); A("ArrowDown", 0x50, true); A("ArrowLeft", 0x4B, true); A("ArrowRight", 0x4D, true);
        A("Insert", 0x52, true); A("Delete", 0x53, true); A("Home", 0x47, true); A("End", 0x4F, true); A("PageUp", 0x49, true); A("PageDown", 0x51, true);
        return d;
    }

    /// combo like "ctrl+alt+Numpad8" or "RightAlt+KeyB"; returns ok | no_key | not_focused | bad_key
    public static string Press(string? combo)
    {
        if (string.IsNullOrWhiteSpace(combo)) return "no_key";
        var parts = combo.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var mods = new List<(ushort, bool)>();
        (ushort, bool)? key = null;
        foreach (var p in parts)
            switch (p.ToLowerInvariant())
            {
                case "ctrl": case "lctrl": mods.Add((0x1D, false)); break;
                case "rctrl": case "rightctrl": mods.Add((0x1D, true)); break;
                case "shift": case "lshift": mods.Add((0x2A, false)); break;
                case "rshift": case "rightshift": mods.Add((0x36, false)); break;
                case "alt": case "lalt": mods.Add((0x38, false)); break;
                case "ralt": case "rightalt": mods.Add((0x38, true)); break;
                default: if (Codes.TryGetValue(p, out var k)) key = k; else return "bad_key"; break;
            }
        if (key == null) return "bad_key";
        if (!GameInFront()) return "not_focused";
        var down = mods.Append(key.Value).ToList();
        Send(down, false);
        Thread.Sleep(45);                       // long enough for the game to see one press
        down.Reverse();
        Send(down, true);
        return "ok";
    }

    static bool GameInFront()
    {
        var h = GetForegroundWindow();
        if (h == IntPtr.Zero) return false;
        GetWindowThreadProcessId(h, out uint pid);
        try { using var p = Process.GetProcessById((int)pid); return p.ProcessName.Equals("StarCitizen", StringComparison.OrdinalIgnoreCase); }
        catch { return false; }
    }

    static void Send(List<(ushort sc, bool ext)> keys, bool up)
    {
        var inputs = keys.Select(k => new INPUT
        {
            type = 1,
            ki = new KEYBDINPUT { wScan = k.sc, dwFlags = 0x0008 /*SCANCODE*/ | (k.ext ? 0x0001u : 0) | (up ? 0x0002u : 0) },
        }).ToArray();
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }
    // INPUT's union is as big as MOUSEINPUT; pad so the size matches on x64
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    struct INPUT { [FieldOffset(0)] public uint type; [FieldOffset(8)] public KEYBDINPUT ki; }

    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
}
