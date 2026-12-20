// The push-to-talk button: any keyboard key, a mouse side button, or a joystick/HOTAS button.
// Keys and mouse buttons are watched with Windows' low-level hooks, which see them while the game has focus,
// and are never blocked: the game still gets the press too. Joysticks are polled through winmm.
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SpaceSimPit;

sealed class TalkButton : IDisposable
{
    string bound = "";
    bool down;
    IntPtr kbHook, mouseHook;
    readonly HookProc kbProc, mouseProc;   // kept alive so the GC can't collect the delegates
    readonly System.Windows.Forms.Timer joyTimer = new() { Interval = 25 };
    readonly uint[] lastButtons = new uint[16];

    /// true = pressed, false = released
    public event Action<bool>? Changed;
    /// while capturing for Setup: the name of the first button pressed
    public event Action<string>? Captured;
    public bool Capturing { get; set; }

    public TalkButton()
    {
        kbProc = KbHook; mouseProc = MouseHook;
        using var mod = Process.GetCurrentProcess().MainModule!;
        var h = GetModuleHandle(mod.ModuleName);
        kbHook = SetWindowsHookEx(13 /*WH_KEYBOARD_LL*/, kbProc, h, 0);
        mouseHook = SetWindowsHookEx(14 /*WH_MOUSE_LL*/, mouseProc, h, 0);
        joyTimer.Tick += (_, _) => PollJoysticks();
        joyTimer.Start();
    }

    public void Bind(string name) { bound = name ?? ""; Set(false); }

    public void Dispose()
    {
        joyTimer.Dispose();
        if (kbHook != IntPtr.Zero) UnhookWindowsHookEx(kbHook);
        if (mouseHook != IntPtr.Zero) UnhookWindowsHookEx(mouseHook);
    }

    void Set(bool d)
    {
        if (d == down) return;
        down = d;
        Changed?.Invoke(d);
    }

    void Seen(string name, bool pressed)
    {
        if (Capturing) { if (pressed) { Capturing = false; Captured?.Invoke(name); } return; }
        if (name.Equals(bound, StringComparison.OrdinalIgnoreCase)) Set(pressed);
    }

    IntPtr KbHook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            int msg = (int)wParam;
            var vk = (Keys)Marshal.ReadInt32(lParam);
            bool pressed = msg is 0x100 or 0x104, released = msg is 0x101 or 0x105;
            if (pressed || released) Seen(vk.ToString(), pressed);
        }
        return CallNextHookEx(kbHook, code, wParam, lParam);
    }

    IntPtr MouseHook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            int msg = (int)wParam;
            if (msg is 0x20B or 0x20C)   // XBUTTONDOWN / UP
            {
                int which = (Marshal.ReadInt32(lParam, 8) >> 16) & 0xFFFF;   // MSLLHOOKSTRUCT.mouseData high word
                Seen(which == 1 ? "XButton1" : "XButton2", msg == 0x20B);
            }
            else if (msg is 0x207 or 0x208) Seen("MiddleButton", msg == 0x207);
        }
        return CallNextHookEx(mouseHook, code, wParam, lParam);
    }

    void PollJoysticks()
    {
        bool wantJoy = Capturing || bound.StartsWith("Joy", StringComparison.OrdinalIgnoreCase);
        if (!wantJoy) return;
        for (uint j = 0; j < 16; j++)
        {
            var info = new JOYINFOEX { dwSize = (uint)Marshal.SizeOf<JOYINFOEX>(), dwFlags = 0x80 /*JOY_RETURNBUTTONS*/ };
            if (joyGetPosEx(j, ref info) != 0) continue;
            uint changed = info.dwButtons ^ lastButtons[j];
            lastButtons[j] = info.dwButtons;
            if (changed == 0) continue;
            for (int b = 0; b < 32; b++)
                if ((changed & (1u << b)) != 0) Seen($"Joy{j + 1}:Button{b + 1}", (info.dwButtons & (1u << b)) != 0);
        }
    }

    public static string Friendly(string name) => string.IsNullOrEmpty(name) ? "(not set)" : name switch
    {
        "XButton1" => "Mouse back button", "XButton2" => "Mouse forward button", "MiddleButton" => "Middle mouse button",
        _ when name.StartsWith("Joy") => name.Replace("Joy", "Joystick ").Replace(":Button", ", button "),
        _ => name + " key",
    };

    delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);

    [StructLayout(LayoutKind.Sequential)]
    struct JOYINFOEX
    {
        public uint dwSize, dwFlags, dwXpos, dwYpos, dwZpos, dwRpos, dwUpos, dwVpos, dwButtons, dwButtonNumber, dwPOV, dwReserved1, dwReserved2;
    }
    [DllImport("winmm.dll")] static extern uint joyGetPosEx(uint id, ref JOYINFOEX info);
}
