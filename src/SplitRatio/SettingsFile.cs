using System.Text.Json;
using System.Text.Json.Serialization;
using SnapProbe;

namespace SplitRatio;

enum EdgeMode
{
    Keep,
    Fill,
}

sealed class Chord
{
    public bool Ctrl { get; set; }
    public bool Alt { get; set; }
    public bool Shift { get; set; }
    public bool Win { get; set; }
    public int Key { get; set; }

    public int Modifiers()
    {
        var mask = 0;
        if (Alt) mask |= 0x0001;
        if (Ctrl) mask |= 0x0002;
        if (Shift) mask |= 0x0004;
        if (Win) mask |= 0x0008;
        return mask;
    }

    public bool Same(Chord other) =>
        Ctrl == other.Ctrl && Alt == other.Alt && Shift == other.Shift && Win == other.Win && Key == other.Key;

    public Chord Copy() => new()
    {
        Ctrl = Ctrl,
        Alt = Alt,
        Shift = Shift,
        Win = Win,
        Key = Key,
    };

    public void SetModifiers(bool ctrl, bool alt, bool shift, bool win)
    {
        Ctrl = ctrl;
        Alt = alt;
        Shift = shift;
        Win = win;
    }

    public string Text()
    {
        var parts = new List<string>();
        if (Ctrl) parts.Add("Ctrl");
        if (Alt) parts.Add("Alt");
        if (Shift) parts.Add("Shift");
        if (Win) parts.Add("Win");
        parts.Add(KeyName(Key));
        return string.Join("+", parts);
    }

    public static string KeyName(int key) => key switch
    {
        0x25 => "Left",
        0x27 => "Right",
        0x26 => "Up",
        0x28 => "Down",
        0xBD => "-",
        >= 0x30 and <= 0x39 => ((char)key).ToString(),
        >= 0x41 and <= 0x5A => ((char)key).ToString(),
        >= 0x70 and <= 0x87 => "F" + (key - 0x6F),
        _ => "0x" + key.ToString("X2"),
    };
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
    public Chord[]? Ratio { get; set; }
    public Chord? Left { get; set; }
    public Chord? Right { get; set; }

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

    public void EnsureBinds()
    {
        if (Ratio is not { Length: 11 })
            Ratio = DefaultRatio();
        for (var index = 0; index < Ratio.Length; index++)
            Ratio[index] ??= DefaultRatioChord(index);
        Left ??= DefaultSide(0x25);
        Right ??= DefaultSide(0x27);
    }

    public Chord Bind(int id)
    {
        EnsureBinds();
        if (id is >= 1 and <= 11)
            return Ratio![id - 1];
        if (id == 12)
            return Left!;
        if (id == 13)
            return Right!;
        throw new ArgumentOutOfRangeException(nameof(id));
    }

    public void SetBind(int id, Chord chord)
    {
        EnsureBinds();
        if (id is >= 1 and <= 11)
            Ratio![id - 1] = chord;
        else if (id == 12)
            Left = chord;
        else if (id == 13)
            Right = chord;
        else
            throw new ArgumentOutOfRangeException(nameof(id));
    }

    public void RetargetModifiers(int previousMask)
    {
        EnsureBinds();
        for (var id = 1; id <= Hotkeys.LastId; id++)
        {
            var chord = Bind(id);
            if (chord.Modifiers() == previousMask)
                chord.SetModifiers(Ctrl, Alt, Shift, Win);
        }
    }

    public int FindDuplicate(int id, Chord chord)
    {
        EnsureBinds();
        for (var other = 1; other <= Hotkeys.LastId; other++)
        {
            if (other != id && Bind(other).Same(chord))
                return other;
        }

        return 0;
    }

    Chord[] DefaultRatio()
    {
        var chords = new Chord[NumberRow.LastIndex + 1];
        for (var index = 0; index <= NumberRow.LastIndex; index++)
            chords[index] = DefaultRatioChord(index);
        return chords;
    }

    Chord DefaultRatioChord(int index) => DefaultSide(Hotkeys.VirtualKey(index));

    Chord DefaultSide(int key) => new()
    {
        Ctrl = Ctrl,
        Alt = Alt,
        Shift = Shift,
        Win = Win,
        Key = key,
    };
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
            {
                var fresh = new Settings();
                fresh.EnsureBinds();
                return fresh;
            }

            var loaded = JsonSerializer.Deserialize<Settings>(File.ReadAllText(Path), Json) ?? new Settings();
            loaded.EnsureBinds();
            return loaded;
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            var fallback = new Settings();
            fallback.EnsureBinds();
            return fallback;
        }
    }

    public static void Save(Settings settings)
    {
        settings.EnsureBinds();
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        var temp = Path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, Json));
        File.Move(temp, Path, overwrite: true);
    }
}
