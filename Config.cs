using System.Text.Json;
using Microsoft.Win32;

namespace ZLKeys;

record Shortcut(string k, string t, bool on);

sealed class Config
{
    public List<Shortcut> shortcuts { get; set; } = new();
    public string lang { get; set; }
    public bool autostart { get; set; } = true;
    public bool checkUpdates { get; set; } = true;
    public int pauseKey { get; set; } = 'K' | 3 << 8;
    public string pauseLabel { get; set; } = "Ctrl+Alt+K";

    public static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ZL Keys");
    static string FilePath => Path.Combine(Folder, "config.json");

    public static Config Load()
    {
        try
        {
            if (File.Exists(FilePath)) return JsonSerializer.Deserialize<Config>(File.ReadAllText(FilePath)) ?? new Config();
        }
        catch (Exception)
        {
            // arquivo estragado: guarda uma cópia antes de começar de novo, para não perder os atalhos
            try { File.Copy(FilePath, FilePath + ".com-erro", true); } catch (Exception) { }
        }
        return new Config();
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, FilePath, true);
    }

    public void ApplyAutostart()
    {
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        if (autostart) key.SetValue("ZL Keys", $"\"{Environment.ProcessPath}\" --tray");
        else key.DeleteValue("ZL Keys", false);
    }

    public string Language
    {
        get
        {
            var l = lang ?? System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return l is "pt" or "es" ? l : "en";
        }
    }
}
