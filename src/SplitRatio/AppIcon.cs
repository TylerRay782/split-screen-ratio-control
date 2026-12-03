namespace SplitRatio;

static class AppIcon
{
    static Icon? _cached;

    public static Icon Get()
    {
        if (_cached is not null)
            return _cached;

        var path = Path.Combine(AppContext.BaseDirectory, "icon.ico");
        if (File.Exists(path))
            _cached = new Icon(path);
        else
            _cached = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;

        return _cached;
    }
}