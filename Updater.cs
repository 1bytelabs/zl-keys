using System.Net.Http;
using System.Text.Json;

namespace ZLKeys;

/// <summary>Pergunta ao GitHub qual é a última release. Só avisa: nada é baixado nem instalado.</summary>
static class Updater
{
    public const string Page = "https://github.com/1bytelabs/zl-keys/releases/latest";

    /// <summary>state: "new" (há versão nova), "current" (em dia) ou "error".</summary>
    public static async Task<(string state, string version)> Check()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("ZLKeys");
            using var doc = JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/1bytelabs/zl-keys/releases/latest"));
            var latest = Version.Parse(doc.RootElement.GetProperty("tag_name").GetString().TrimStart('v', 'V'));
            var mine = typeof(Updater).Assembly.GetName().Version;
            bool newer = latest > new Version(mine.Major, mine.Minor, mine.Build);
            return (newer ? "new" : "current", latest.ToString());
        }
        catch (Exception) { return ("error", null); }
    }
}
