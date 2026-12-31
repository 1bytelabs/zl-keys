using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;

namespace ZLKeys;

/// <summary>
/// Vigia o teclado e troca a abreviação pelo texto. Só usa o teclado do Windows:
/// não injeta nada em outros programas e não guarda o que é digitado (só a palavra atual, na memória).
/// </summary>
sealed class Engine
{
    const int MaxWord = 10;                       // tamanho máximo de um atalho
    static readonly IntPtr Mine = 0x5A4B;         // marca das teclas que o próprio programa envia

    volatile Dictionary<string, string> map = new(StringComparer.OrdinalIgnoreCase);
    public volatile bool Paused;
    /// <summary>Tecla de pausa: código da tecla + (Ctrl 1, Alt 2, Shift 4) nos 8 bits seguintes.</summary>
    public volatile int PauseKey = 'K' | 3 << 8;
    public volatile bool Capturing;               // a tela está lendo a nova tecla de pausa
    public event Action PauseHotkey;

    readonly StringBuilder word = new();
    bool overflow;                                // palavra maior que um atalho: ignora até o próximo separador
    int swallowUp;
    IntPtr lastWindow;
    readonly BlockingCollection<(int back, string text, int trigger)> queue = new();
    HookProc keyProc, mouseProc;                  // referências mantidas para o coletor não apagar

    public void SetShortcuts(IEnumerable<Shortcut> list)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in list) if (s.on && !string.IsNullOrEmpty(s.k)) d[s.k] = s.t ?? "";
        map = d;
    }

    public void Start()
    {
        new Thread(HookThread) { IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start();
        new Thread(SendThread) { IsBackground = true }.Start();
    }

    void HookThread()
    {
        keyProc = OnKey;
        mouseProc = OnMouse;
        SetWindowsHookEx(13, keyProc, GetModuleHandle(null), 0);
        SetWindowsHookEx(14, mouseProc, GetModuleHandle(null), 0);
        Application.Run();                        // o gancho precisa de um laço de mensagens próprio
    }

    void Reset() { word.Clear(); overflow = false; }

    IntPtr OnMouse(int code, IntPtr wp, IntPtr lp)
    {
        // clique muda o lugar da digitação: recomeça a palavra (movimento é ignorado)
        if (code >= 0 && (wp == 0x201 || wp == 0x204 || wp == 0x207)) Reset();
        return CallNextHookEx(0, code, wp, lp);
    }

    static bool Down(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    IntPtr OnKey(int code, IntPtr wp, IntPtr lp)
    {
        if (code < 0) return CallNextHookEx(0, code, wp, lp);
        var k = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lp);
        if (k.extra == Mine) return CallNextHookEx(0, code, wp, lp);
        int vk = (int)k.vk;
        bool down = wp == 0x100 || wp == 0x104;
        if (!down)
        {
            if (vk == swallowUp) { swallowUp = 0; return 1; }
            return CallNextHookEx(0, code, wp, lp);
        }

        bool ctrl = Down(0x11), alt = Down(0x12), win = Down(0x5B) || Down(0x5C);
        if (Capturing) { Reset(); return CallNextHookEx(0, code, wp, lp); }
        int combo = vk | ((ctrl ? 1 : 0) | (alt ? 2 : 0) | (Down(0x10) ? 4 : 0)) << 8;
        if (combo == PauseKey && !win)
        {
            if (swallowUp != vk) PauseHotkey?.Invoke();   // tecla segurada não fica alternando
            Reset(); swallowUp = vk; return 1;
        }
        if (vk is 0x10 or 0x11 or 0x12 or 0x14 or 0x5B or 0x5C or >= 0xA0 and <= 0xA5) return CallNextHookEx(0, code, wp, lp);

        var window = GetForegroundWindow();
        if (window != lastWindow) { lastWindow = window; Reset(); }

        if (vk is 0x0D or 0x20)                   // Enter ou espaço
        {
            if (!Paused && !overflow && !ctrl && !alt && !win && word.Length > 0 && map.TryGetValue(word.ToString(), out var text))
            {
                queue.Add((word.Length, text, vk));
                Reset();
                swallowUp = vk;
                return 1;                         // a tecla é reenviada depois do texto
            }
            Reset();
        }
        else if (vk == 0x08) { if (ctrl) Reset(); else if (word.Length > 0 && !overflow) word.Length--; }
        else if ((ctrl && !alt) || win || (alt && !ctrl)) Reset();
        else
        {
            var c = ToChar(vk, k.scan, window, ctrl && alt);
            if (c == null) { if (vk is 0x09 or 0x1B or >= 0x21 and <= 0x2E) Reset(); }
            else if (word.Length >= MaxWord) overflow = true;
            else word.Append(c.Value);
        }
        return CallNextHookEx(0, code, wp, lp);
    }

    static char? ToChar(int vk, uint scan, IntPtr window, bool altGr)
    {
        var state = new byte[256];
        if (Down(0x10)) state[0x10] = 0x80;
        if (altGr) { state[0x11] = 0x80; state[0x12] = 0x80; }
        if ((GetKeyState(0x14) & 1) != 0) state[0x14] = 1;
        var layout = GetKeyboardLayout(GetWindowThreadProcessId(window, out _));
        var buf = new char[4];
        // bit 2: não altera o estado do teclado (preserva os acentos)
        int n = ToUnicodeEx((uint)vk, scan, state, buf, buf.Length, 4, layout);
        return n == 1 && !char.IsControl(buf[0]) ? buf[0] : null;
    }

    // ---------- escrita ----------
    void SendThread()
    {
        foreach (var (back, text, trigger) in queue.GetConsumingEnumerable())
        {
            foreach (var shift in new[] { 0xA0, 0xA1 }) if (Down(shift)) Key(shift, false);
            var layout = GetKeyboardLayout(GetWindowThreadProcessId(GetForegroundWindow(), out _));
            for (int i = 0; i < back; i++) Tap(0x08);
            foreach (var ch in text.Replace("\r", "")) Type(ch, layout);
            Tap(trigger);
        }
    }

    static void Type(char ch, IntPtr layout)
    {
        if (ch == '\n') { Key(0xA0, true); Tap(0x0D); Key(0xA0, false); return; }   // Shift+Enter: quebra sem enviar
        if (ch == ' ') { Tap(0x20); return; }
        short r = VkKeyScanEx(ch, layout);
        int vk = r & 0xFF, mods = (r >> 8) & 0xFF;
        bool dead = r != -1 && (MapVirtualKeyEx((uint)vk, 2, layout) & 0x80000000) != 0;
        if (r == -1 || dead || mods > 1) { Unicode(ch); return; }
        bool shift = (mods & 1) != 0;
        if (char.IsLetter(ch) && (GetKeyState(0x14) & 1) != 0) shift = !shift;
        if (shift) Key(0xA0, true);
        Tap(vk);
        if (shift) Key(0xA0, false);
    }

    static void Tap(int vk) { Key(vk, true); Key(vk, false); Thread.Sleep(2); }

    static void Key(int vk, bool down) =>
        Send(new KEYBDINPUT { vk = (ushort)vk, scan = (ushort)MapVirtualKeyEx((uint)vk, 0, 0), flags = down ? 0u : 2u, extra = Mine });

    static void Unicode(char ch)
    {
        Send(new KEYBDINPUT { scan = ch, flags = 4, extra = Mine });
        Send(new KEYBDINPUT { scan = ch, flags = 4 | 2, extra = Mine });
        Thread.Sleep(2);
    }

    static void Send(KEYBDINPUT key)
    {
        var input = new[] { new INPUT { type = 1, u = new InputUnion { ki = key } } };
        SendInput(1, input, Marshal.SizeOf<INPUT>());
    }

    // ---------- Windows ----------
    delegate IntPtr HookProc(int code, IntPtr wp, IntPtr lp);
    [StructLayout(LayoutKind.Sequential)] struct KBDLLHOOKSTRUCT { public uint vk, scan, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Explicit)] struct InputUnion { [FieldOffset(0)] public KEYBDINPUT ki; [FieldOffset(0)] public MOUSEINPUT mi; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public InputUnion u; }

    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wp, IntPtr lp);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern short GetKeyState(int vk);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint thread);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int ToUnicodeEx(uint vk, uint scan, byte[] state, [Out] char[] buf, int size, uint flags, IntPtr layout);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern short VkKeyScanEx(char ch, IntPtr layout);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint MapVirtualKeyEx(uint code, uint type, IntPtr layout);
    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inputs, int size);
}
