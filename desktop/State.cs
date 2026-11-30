using System.Text.Json;
using System.Text.Json.Serialization;

namespace Odak;

public class Settings
{
    public int Focus { get; set; } = 25;
    public int Short { get; set; } = 5;
    public int Long { get; set; } = 15;
    public int LongEvery { get; set; } = 4;
    public bool AutoNext { get; set; } = true;
    public bool Sound { get; set; } = true;
    public bool TopMost { get; set; }
}

public class TaskItem
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public bool Done { get; set; }
    public int Pomos { get; set; }
}

public class SessionRecord
{
    public DateTime At { get; set; }
    public string Mode { get; set; } = "focus";
    public int Minutes { get; set; }
    public string Label { get; set; } = "";
}

public class AppState
{
    public Settings Settings { get; set; } = new();
    public List<TaskItem> Tasks { get; set; } = new();
    public string? ActiveTask { get; set; }
    public string Day { get; set; } = "";
    public int CompletedToday { get; set; }
    public int TotalSessions { get; set; }
    public int TotalMinutes { get; set; }
    public int Cycle { get; set; }
    public List<SessionRecord> History { get; set; } = new();
    public int WindowX { get; set; } = -1;
    public int WindowY { get; set; } = -1;

    // --- kayıt / yükleme ---
    static readonly JsonSerializerOptions Opts = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Folder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Odak");

    public static string FilePath => Path.Combine(Folder, "state.json");

    public static string TodayKey() => DateTime.Now.ToString("yyyy-MM-dd");

    public static AppState Load()
    {
        AppState s;
        try
        {
            s = File.Exists(FilePath)
                ? JsonSerializer.Deserialize<AppState>(File.ReadAllText(FilePath), Opts) ?? new AppState()
                : new AppState();
        }
        catch { s = new AppState(); }

        s.Settings ??= new Settings();
        s.Tasks ??= new();
        s.History ??= new();
        s.Settings.Focus = Math.Clamp(s.Settings.Focus, 1, 180);
        s.Settings.Short = Math.Clamp(s.Settings.Short, 1, 120);
        s.Settings.Long = Math.Clamp(s.Settings.Long, 1, 180);
        s.Settings.LongEvery = Math.Clamp(s.Settings.LongEvery, 2, 12);
        if (s.Day != TodayKey())
        {
            s.Day = TodayKey();
            s.CompletedToday = 0;
            s.History.RemoveAll(h => h.At.Date < DateTime.Today);
        }
        return s;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, Opts));
            File.Copy(tmp, FilePath, true);
            File.Delete(tmp);
        }
        catch { }
    }
}
