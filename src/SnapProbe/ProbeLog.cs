using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace SnapProbe;

static class ProbeLog
{
    const int ErrorSharingViolation = 32;
    const int ErrorLockViolation = 33;
    const int ErrorUnableToRemoveReplaced = 1175;

    static readonly JsonSerializerOptions JsonOptions = CreateOptions();

    static JsonSerializerOptions CreateOptions()
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(static info =>
        {
            if (info.Type != typeof(WindowBox))
                return;

            for (var i = info.Properties.Count - 1; i >= 0; i--)
            {
                if (info.Properties[i].Name is "Width" or "Height")
                    info.Properties.RemoveAt(i);
            }
        });

        return new JsonSerializerOptions
        {
            TypeInfoResolver = resolver,
            Converters =
            {
                new JsonStringEnumConverter<Axis>(),
                new RatioJsonConverter(),
            },
        };
    }

    public static void Append(string path, ProbeSample sample)
    {
        var prior = File.Exists(path) ? File.ReadAllText(path) : "";
        if (prior.Length > 0 && !prior.EndsWith('\n'))
            prior += "\n";

        Publish(path, prior + Serialize(sample) + "\n");
    }

    public static void Overwrite(string path, IReadOnlyList<ProbeSample> samples)
    {
        Publish(path, string.Join('\n', samples.Select(Serialize)) + "\n");
    }

    static string Serialize(ProbeSample sample) => JsonSerializer.Serialize(sample, JsonOptions);

    static void Publish(string path, string text)
    {
        var finalPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(finalPath)!;
        Directory.CreateDirectory(directory);
        DeleteStaleTemps(directory, Path.GetFileName(finalPath));

        var tempPath = finalPath + "." + Guid.NewGuid().ToString("n") + ".tmp";
        try
        {
            File.WriteAllText(tempPath, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            Commit(tempPath, finalPath);
        }
        catch
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
            throw;
        }
    }

    static void Commit(string tempPath, string finalPath)
    {
        if (!File.Exists(finalPath))
        {
            File.Move(tempPath, finalPath);
            return;
        }

        IOException? blocked = null;
        for (var attempt = 0; attempt < 8; attempt++)
        {
            try
            {
                File.Replace(tempPath, finalPath, destinationBackupFileName: null);
                return;
            }
            catch (IOException ex) when (IsBlocked(ex))
            {
                blocked = ex;
                Thread.Sleep(25 * (attempt + 1));
            }
        }

        try
        {
            File.Move(tempPath, finalPath, overwrite: true);
        }
        catch (IOException) when (blocked is not null)
        {
            throw blocked;
        }
    }

    static bool IsBlocked(IOException ex) =>
        (ex.HResult & 0xFFFF) is ErrorSharingViolation or ErrorLockViolation or ErrorUnableToRemoveReplaced;

    static void DeleteStaleTemps(string directory, string finalName)
    {
        foreach (var stale in Directory.EnumerateFiles(directory, finalName + ".*.tmp"))
        {
            try
            {
                File.Delete(stale);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    sealed class RatioJsonConverter : JsonConverter<Ratio>
    {
        public override Ratio Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            throw new NotSupportedException();

        public override void Write(Utf8JsonWriter writer, Ratio value, JsonSerializerOptions options) =>
            writer.WriteNumberValue(value.Value);
    }
}
