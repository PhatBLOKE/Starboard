// The push-to-talk button: any keyboard key, a mouse side button, or a joystick/HOTAS button.
// Keys and mouse buttons are watched with Windows' low-level hooks, which see them while the game has focus,
// and are never blocked: the game still gets the press too.
//
// Low-level hooks make Windows wait for the hooking thread on EVERY key press and mouse move in the whole system,
// so they run on their own background thread that does nothing else, the callbacks only note the event and
// return at once, and each hook is only installed while it's actually needed (a key or mouse button is bound, or
// Setup is listening for one). Joysticks are polled on another background thread, and only the ones plugged in.
using System.Runtime.InteropServices;

namespace SpaceSimPit;

sealed class TalkButton : IDisposable
{
    readonly SynchronizationContext? ui = SynchronizationContext.Current;
    volatile string bound = "";
    volatile bool capturing;
    bool down;
    readonly HookProc kbProc, mouseProc;   // kept alive so the GC can't collect the delegates
    IntPtr kbHook, mouseHook;
    uint hookThreadId;
    readonly Thread hookThread, joyThread;
    readonly ManualResetEventSlim hookReady = new();
    volatile bool stopping;
    const uint WM_APP_REHOOK = 0x8001, WM_QUIT = 0x0012;

    /// true = pressed, false = released (raised on the UI thread)
    public event Action<bool>? Changed;
    /// while capturing for Setup: the name of the first button pressed (raised on the UI thread)
    public event Action<string>? Captured;

    public bool Capturing { get => capturing; set { capturing = value; Rehook(); } }

    public TalkButton()
    {
        kbProc = KbHook; mouseProc = MouseHook;
        hookThread = new Thread(HookLoop) { IsBackground = true, Name = "talk button hooks" };
        hookThread.Start();
        hookReady.Wait(2000);
        joyThread = new Thread(JoyLoop) { IsBackground = true, Name = "talk button joysticks", Priority = ThreadPriority.BelowNormal };
        joyThread.Start();
    }

    public void Bind(string name)
    {
        bound = name ?? "";
        Raise(false);
        Rehook();
    }

    static bool IsMouse(string n) => n is "XButton1" or "XButton2" or "MiddleButton";
    static bool IsJoy(string n) => n.StartsWith("Joy", StringComparison.OrdinalIgnoreCase);

    void Rehook() { if (hookThreadId != 0) PostThreadMessage(hookThreadId, WM_APP_REHOOK, IntPtr.Zero, IntPtr.Zero); }

    // ------------------------------------------------------------------ hook thread
    void HookLoop()
    {
        hookThreadId = GetCurrentThreadId();
        PeekMessage(out _, IntPtr.Zero, 0, 0, 0);   // makes sure this thread has a message queue before anyone posts to it
        hookReady.Set();
        Apply();
        while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
        {
            if (msg.message == WM_APP_REHOOK) { Apply(); continue; }
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }
        Unhook(ref kbHook); Unhook(ref mouseHook);
    }

    // install only the hooks that are needed right now
    void Apply()
    {
        var b = bound;
        bool wantKb = capturing || (b.Length > 0 && !IsMouse(b) && !IsJoy(b));
        bool wantMouse = capturing || IsMouse(b);
        var mod = GetModuleHandle(null);
        if (wantKb && kbHook == IntPtr.Zero) kbHook = SetWindowsHookEx(13 /*WH_KEYBOARD_LL*/, kbProc, mod, 0);
        if (!wantKb) Unhook(ref kbHook);
        if (wantMouse && mouseHook == IntPtr.Zero) mouseHook = SetWindowsHookEx(14 /*WH_MOUSE_LL*/, mouseProc, mod, 0);
        if (!wantMouse) Unhook(ref mouseHook);
    }

    static void Unhook(ref IntPtr h) { if (h != IntPtr.Zero) { UnhookWindowsHookEx(h); h = IntPtr.Zero; } }

    IntPtr KbHook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            int msg = (int)wParam;
            bool pressed = msg is 0x100 or 0x104, released = msg is 0x101 or 0x105;
            if (pressed || released) Seen(((Keys)Marshal.ReadInt32(lParam)).ToString(), pressed);
        }
        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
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
            // mouse moves (0x200) fall straight through
        }
        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    // called from the hook and joystick threads: decide quickly, then hand over to the UI thread
    void Seen(string name, bool pressed)
    {
        if (capturing)
        {
            if (!pressed) return;
            capturing = false;
            Rehook();
            Post(() => Captured?.Invoke(name));
            return;
        }
        if (name.Equals(bound, StringComparison.OrdinalIgnoreCase)) Raise(pressed);
    }

    void Raise(bool d)
    {
        lock (this) { if (d == down) return; down = d; }
        Post(() => Changed?.Invoke(d));
    }

    void Post(Action a) { if (ui != null) ui.Post(_ => a(), null); else a(); }

    // ------------------------------------------------------------------ joystick thread
    void JoyLoop()
    {
        var present = new List<uint>();
        var last = new uint[16];
        long nextScan = 0;
        while (!stopping)
        {
            var b = bound;
            if (!capturing && !IsJoy(b)) { Thread.Sleep(250); continue; }
            if (Environment.TickCount64 >= nextScan)
            {
                // which joystick slots are actually plugged in (asking empty slots can be slow, so only every few seconds)
                present.Clear();
                var caps = new JOYCAPS();
                int size = Marshal.SizeOf<JOYCAPS>();
                for (uint j = 0; j < 16; j++)
                    if (joyGetDevCaps((UIntPtr)j, ref caps, (uint)size) == 0)
                    {
                        var info = new JOYINFOEX { dwSize = (uint)Marshal.SizeOf<JOYINFOEX>(), dwFlags = 0x80 };
                        if (joyGetPosEx(j, ref info) == 0) { present.Add(j); last[j] = info.dwButtons; }
                    }
                nextScan = Environment.TickCount64 + 5000;
            }
            foreach (var j in present)
            {
                var info = new JOYINFOEX { dwSize = (uint)Marshal.SizeOf<JOYINFOEX>(), dwFlags = 0x80 /*JOY_RETURNBUTTONS*/ };
                if (joyGetPosEx(j, ref info) != 0) { nextScan = 0; continue; }
                uint changed = info.dwButtons ^ last[j];
                last[j] = info.dwButtons;
                if (changed == 0) continue;
                for (int i = 0; i < 32; i++)
                    if ((changed & (1u << i)) != 0) Seen($"Joy{j + 1}:Button{i + 1}", (info.dwButtons & (1u << i)) != 0);
            }
            Thread.Sleep(25);
        }
    }

    public static string Friendly(string name) => string.IsNullOrEmpty(name) ? "(not set)" : name switch
    {
        "XButton1" => "Mouse back button", "XButton2" => "Mouse forward button", "MiddleButton" => "Middle mouse button",
        _ when name.StartsWith("Joy") => name.Replace("Joy", "Joystick ").Replace(":Button", ", button "),
        _ => name + " key",
    };

    public void Dispose()
    {
        stopping = true;
        if (hookThreadId != 0) PostThreadMessage(hookThreadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        hookThread.Join(1000);
    }

    // ------------------------------------------------------------------ Win32
    delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public POINT pt; }
    [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc fn, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint min, uint max);
    [DllImport("user32.dll")] static extern bool PeekMessage(out MSG m, IntPtr h, uint min, uint max, uint remove);
    [DllImport("user32.dll")] static extern bool TranslateMessage(ref MSG m);
    [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref MSG m);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint thread, uint msg, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string? name);

    [StructLayout(LayoutKind.Sequential)]
    struct JOYINFOEX { public uint dwSize, dwFlags, dwXpos, dwYpos, dwZpos, dwRpos, dwUpos, dwVpos, dwButtons, dwButtonNumber, dwPOV, dwReserved1, dwReserved2; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct JOYCAPS
    {
        public ushort wMid, wPid;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szPname;
        public uint wXmin, wXmax, wYmin, wYmax, wZmin, wZmax, wNumButtons, wPeriodMin, wPeriodMax, wRmin, wRmax, wUmin, wUmax, wVmin, wVmax, wCaps, wMaxAxes, wNumAxes, wMaxButtons;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szRegKey;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szOEMVxD;
    }
    [DllImport("winmm.dll")] static extern uint joyGetPosEx(uint id, ref JOYINFOEX info);
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern uint joyGetDevCaps(UIntPtr id, ref JOYCAPS caps, uint size);
}
