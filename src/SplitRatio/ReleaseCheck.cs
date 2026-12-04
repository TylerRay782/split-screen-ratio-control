using System.Net.Http.Headers;
using System.Text.Json;

namespace SplitRatio;

static class ReleaseCheck
{
    public const string LatestUrl = "https://api.github.com/repos/TylerRay782/split-screen-ratio-control/releases/latest";

    public readonly record struct Result(string Kind, string Text, string? Url);

    public static async Task<Result> Check(Version local, CancellationToken cancel)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
            client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Split-screen-ratio", VersionText(local)));
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            using var response = await client.GetAsync(LatestUrl, cancel);
            if (!response.IsSuccessStatusCode)
                return Offline();

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancel));
            var root = doc.RootElement;
            if (!root.TryGetProperty("tag_name", out var tagValue))
                return Offline();

            var tag = tagValue.GetString() ?? "";
            if (!TryTag(tag, out var remote))
                return Offline();

            var url = root.TryGetProperty("html_url", out var urlValue) ? urlValue.GetString() : null;
            if (Compare(remote, local) > 0)
                return new Result("newer", "有新版本 " + tag, url);

            return new Result("current", "已是当前版本。", null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
        {
            return Offline();
        }
    }

    public static int Compare(Version remote, Version local)
    {
        var major = remote.Major.CompareTo(local.Major);
        if (major != 0)
            return major;
        var minor = remote.Minor.CompareTo(local.Minor);
        if (minor != 0)
            return minor;
        return Part(remote.Build).CompareTo(Part(local.Build));
    }

    public static bool TryTag(string tag, out Version version)
    {
        version = new Version(0, 0);
        if (tag.StartsWith('v') || tag.StartsWith('V'))
            tag = tag[1..];
        return Version.TryParse(tag, out version!);
    }

    public static string VersionText(Version version) =>
        $"{version.Major}.{version.Minor}.{Part(version.Build)}";

    static int Part(int value) => value < 0 ? 0 : value;

    static Result Offline() => new("offline", "暂时连不上 GitHub。", null);
}
