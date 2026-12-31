using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ZLKeys;

/// <summary>Janela sem a borda padrão: a barra de título é desenhada pela tela (igual ao preview).</summary>
sealed class MainWindow : Form
{
    readonly App app;
    readonly WebView2 web = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(10, 9, 20) };

    public MainWindow(App app)
    {
        this.app = app;
        Text = "ZL Keys";
        Icon = App.AppIcon();
        BackColor = Color.FromArgb(10, 9, 20);
        StartPosition = FormStartPosition.CenterScreen;
        float scale = DeviceDpi / 96f;
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Size = new Size(Math.Min((int)(840 * scale), area.Width), Math.Min((int)(680 * scale), area.Height));
        MinimumSize = new Size(Math.Min((int)(720 * scale), area.Width), Math.Min((int)(480 * scale), area.Height));
        Padding = new Padding(3);                  // faixa para redimensionar pelas bordas
        Controls.Add(web);
        Deactivate += (_, _) => app.Engine.Capturing = false;
        FormClosed += (_, _) => app.Engine.Capturing = false;
        Load += async (_, _) => await Start();
    }

    async Task Start()
    {
        try
        {
            var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZL Keys", "webview");
            var env = await CoreWebView2Environment.CreateAsync(null, data);
            if (IsDisposed) return;
            await web.EnsureCoreWebView2Async(env);
            if (IsDisposed) return;
            var core = web.CoreWebView2;
            core.Settings.IsNonClientRegionSupportEnabled = true;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.SetVirtualHostNameToFolderMapping("zlkeys.app", Path.Combine(AppContext.BaseDirectory, "ui"), CoreWebView2HostResourceAccessKind.Allow);
            core.NewWindowRequested += (_, e) => { e.Handled = true; OpenLink(e.Uri); };
            core.NavigationStarting += (_, e) => { if (!e.Uri.StartsWith("https://zlkeys.app/")) e.Cancel = true; };
            core.WebMessageReceived += OnMessage;
            // procura atualização a cada abertura da janela (se a chave estiver ligada)
            core.NavigationCompleted += (_, _) => { if (app.Config.checkUpdates) CheckUpdate(); };
            var c = app.Config;
            var init = JsonSerializer.Serialize(new { c.shortcuts, lang = c.Language, c.autostart, c.checkUpdates, c.pauseLabel, paused = app.Engine.Paused });
            await core.AddScriptToExecuteOnDocumentCreatedAsync($"window.ZL={init};");
            core.Navigate("https://zlkeys.app/index.html");
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            MessageBox.Show("Não foi possível abrir a tela do ZL Keys. Verifique se o Microsoft Edge WebView2 está instalado.\n\n" + ex.Message, "ZL Keys");
            Close();
        }
    }

    static void OpenLink(string url)
    {
        if (url.StartsWith("https://")) Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }

    void Post(object message) => web.CoreWebView2?.PostWebMessageAsJson(JsonSerializer.Serialize(message));
    public void SendPaused() => Post(new { type = "paused", value = app.Engine.Paused });

    void OnMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        using var doc = JsonDocument.Parse(e.WebMessageAsJson);
        var m = doc.RootElement;
        var c = app.Config;
        switch (m.GetProperty("type").GetString())
        {
            case "save":
                c.shortcuts = m.GetProperty("shortcuts").Deserialize<List<Shortcut>>();
                app.Engine.SetShortcuts(c.shortcuts);
                c.Save();
                break;
            case "lang": c.lang = m.GetProperty("value").GetString(); c.Save(); app.UpdateTray(); break;
            case "autostart": c.autostart = m.GetProperty("value").GetBoolean(); c.Save(); c.ApplyAutostart(); break;
            case "checkUpdates": c.checkUpdates = m.GetProperty("value").GetBoolean(); c.Save(); break;
            case "pause": app.TogglePause(); break;
            case "capture": app.Engine.Capturing = m.GetProperty("value").GetBoolean(); break;
            case "pauseKey":
                c.pauseKey = app.Engine.PauseKey = m.GetProperty("value").GetInt32();
                c.pauseLabel = m.GetProperty("label").GetString();
                c.Save();
                break;
            case "min": WindowState = FormWindowState.Minimized; break;
            case "max": WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; break;
            case "close": BeginInvoke(Close); break;      // o X leva para a bandeja
            case "open": OpenLink(m.GetProperty("value").GetString()); break;
            case "export": BeginInvoke(Export); break;
            case "checkNow": CheckUpdate(); break;
            case "import": BeginInvoke(Import); break;
        }
    }

    async void CheckUpdate()
    {
        var (state, version) = await Updater.Check();
        if (!IsDisposed) Post(new { type = "update", state, version });
    }

    void Export()
    {
        using var d = new SaveFileDialog { Filter = "ZL Keys (*.json)|*.json", FileName = "atalhos-zlkeys.json" };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        try { File.WriteAllText(d.FileName, JsonSerializer.Serialize(app.Config.shortcuts, new JsonSerializerOptions { WriteIndented = true })); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "ZL Keys"); }
    }

    void Import()
    {
        using var d = new OpenFileDialog { Filter = "ZL Keys (*.json)|*.json" };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var list = JsonSerializer.Deserialize<List<Shortcut>>(File.ReadAllText(d.FileName))
                .Where(s => s.k is { Length: > 0 and <= 10 } && !s.k.Any(char.IsWhiteSpace) && s.t != null).ToList();
            Post(new { type = "import", shortcuts = list });   // a tela junta com os atuais e manda salvar
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "ZL Keys"); }
    }

    // ---------- moldura ----------
    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.Style |= 0x00040000 | 0x00020000 | 0x00010000;   // redimensionar, minimizar, maximizar
            return p;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int round = 2, border = 0x00A8395C;        // cantos arredondados e borda roxa (Windows 11)
        DwmSetWindowAttribute(Handle, 33, ref round, 4);
        DwmSetWindowAttribute(Handle, 34, ref border, 4);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x83 && m.WParam != 0)        // WM_NCCALCSIZE: tira a barra padrão
        {
            if (IsZoomed(Handle))
            {
                var r = Marshal.PtrToStructure<RECT>(m.LParam);
                var a = Screen.FromHandle(Handle).WorkingArea;
                r.left = a.Left; r.top = a.Top; r.right = a.Right; r.bottom = a.Bottom;
                Marshal.StructureToPtr(r, m.LParam, false);
            }
            m.Result = 0;
            return;
        }
        if (m.Msg == 0x84)                         // WM_NCHITTEST: bordas para redimensionar
        {
            var p = PointToClient(new Point((short)((long)m.LParam & 0xFFFF), (short)(((long)m.LParam >> 16) & 0xFFFF)));
            const int g = 6;
            bool l = p.X < g, r = p.X >= ClientSize.Width - g, t = p.Y < g, b = p.Y >= ClientSize.Height - g;
            int hit = t && l ? 13 : t && r ? 14 : b && l ? 16 : b && r ? 17 : l ? 10 : r ? 11 : t ? 12 : b ? 15 : 1;
            m.Result = hit;
            return;
        }
        base.WndProc(ref m);
    }

    [StructLayout(LayoutKind.Sequential)] struct RECT { public int left, top, right, bottom; }
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr window);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}
