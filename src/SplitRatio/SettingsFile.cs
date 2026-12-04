using System.Text.Json;
using System.Text.Json.Serialization;

namespace SplitRatio;

enum EdgeMode
{
    Keep,
    Fill,
}

sealed class Settings
{
    public bool Ctrl { get; set; } = true;
    public bool Alt { get; set; } = true;
    public bool Shift { get; set; }
    public bool Win { get; set; }
    public EdgeMode Key1 { get; set; } = EdgeMode.Keep;

    [JsonPropertyName("Key0")]
    public EdgeMode KeyHyphen { get; set; } = EdgeMode.Keep;
    public int DoublePressMs { get; set; } = 700;
    public int AnimationMs { get; set; } = 400;

    public int HotkeyModifiers()
    {
        var mask = 0;
        if (Alt) mask |= 0x0001;
        if (Ctrl) mask |= 0x0002;
        if (Shift) mask |= 0x0004;
        if (Win) mask |= 0x0008;
        return mask;
    }

    public string ChordText()
    {
        var parts = new List<string>();
        if (Ctrl) parts.Add("Ctrl");
        if (Alt) parts.Add("Alt");
        if (Shift) parts.Add("Shift");
        if (Win) parts.Add("Win");
        return parts.Count == 0 ? "未选择修饰键" : string.Join("+", parts);
    }
}

static class SettingsFile
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static string Path { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SplitRatio",
        "settings.json");

    public static Settings Load()
    {
        try
        {
            if (!File.Exists(Path))
                return new Settings();
            return JsonSerializer.Deserialize<Settings>(File.ReadAllText(Path), Json) ?? new Settings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return new Settings();
        }
    }

    public static void Save(Settings settings)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        var temp = Path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, Json));
        File.Move(temp, Path, overwrite: true);
    }
}
