using System.Runtime.InteropServices;

namespace ZLKeys;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        using var mutex = new Mutex(true, "ZLKeys_1ByteLabs", out bool first);
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, "ZLKeys_1ByteLabs_Show");
        if (!first) { show.Set(); return; }        // já aberto: só mostra a janela

        ApplicationConfiguration.Initialize();
        Application.Run(new App(args.Contains("--tray"), show));
    }
}

/// <summary>Vive na bandeja. A janela só existe enquanto está aberta.</summary>
sealed class App : ApplicationContext
{
    public readonly Config Config = Config.Load();
    public readonly Engine Engine = new();
    readonly NotifyIcon tray = new();
    readonly Control ui = new();
    MainWindow window;

    public static Icon AppIcon(int size = 32)
    {
        using var s = typeof(App).Assembly.GetManifestResourceStream("icon.ico");
        return new Icon(s, size, size);
    }

    public App(bool startInTray, EventWaitHandle show)
    {
        ui.CreateControl();
        _ = ui.Handle;
        Engine.SetShortcuts(Config.shortcuts);
        Engine.PauseKey = Config.pauseKey;
        Engine.PauseHotkey += () => ui.BeginInvoke(TogglePause);
        Engine.Start();
        try { Config.ApplyAutostart(); } catch (Exception) { }

        tray.Icon = AppIcon(SystemInformation.SmallIconSize.Width);
        tray.ContextMenuStrip = new ContextMenuStrip();
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Open(); };
        UpdateTray();
        tray.Visible = true;

        ThreadPool.RegisterWaitForSingleObject(show, (_, _) => ui.BeginInvoke(Open), null, -1, false);
        if (!startInTray) Open();
    }

    public void UpdateTray()
    {
        int i = Config.Language == "pt" ? 0 : Config.Language == "en" ? 1 : 2;
        tray.Text = "ZL Keys" + (Engine.Paused ? new[] { " (pausado)", " (paused)", " (en pausa)" }[i] : "");
        var menu = tray.ContextMenuStrip.Items;
        menu.Clear();
        menu.Add(new[] { "Atalhos", "Shortcuts", "Atajos" }[i], null, (_, _) => Open());
        menu.Add(new[] { "Sair", "Quit", "Salir" }[i], null, (_, _) => Quit());
    }

    public void TogglePause()
    {
        Engine.Paused = !Engine.Paused;
        UpdateTray();
        window?.SendPaused();
    }

    void Open()
    {
        if (window == null)
        {
            window = new MainWindow(this);
            window.FormClosed += (_, _) =>
            {
                window = null;
                // devolve a memória da tela ao Windows enquanto fica só na bandeja
                GC.Collect();
                EmptyWorkingSet(System.Diagnostics.Process.GetCurrentProcess().Handle);
            };
            window.Show();
        }
        if (window.WindowState == FormWindowState.Minimized) window.WindowState = FormWindowState.Normal;
        window.Activate();
        SetForegroundWindow(window.Handle);
    }

    void Quit()
    {
        tray.Visible = false;
        window?.Close();
        ExitThread();
    }

    [DllImport("psapi.dll")] static extern bool EmptyWorkingSet(IntPtr process);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
}
