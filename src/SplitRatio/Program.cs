using System.Globalization;
using System.Runtime.InteropServices;

namespace SplitRatio;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        Desktop.EnableDpi();
        if (args.Length == 2 && args[0] == "--apply-digit")
            return ApplyDigit(args[1]);

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
        return 0;
    }

    static int ApplyDigit(string text)
    {
        AttachConsole(-1);
        var output = Console.OpenStandardOutput();
        var error = Console.OpenStandardError();
        Console.SetOut(new StreamWriter(output) { AutoFlush = true });
        Console.SetError(new StreamWriter(error) { AutoFlush = true });

        if (!int.TryParse(text, out var key) || key is < 0 or > 9)
        {
            Console.Error.WriteLine("用法：分屏比例 --apply-digit <0-9>。1 在最左，0 在最右。");
            return 1;
        }

        try
        {
            var index = key == 0 ? 9 : key - 1;
            var outcome = Arrange.ApplyDigit(index, SettingsFile.Load());
            Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"ratio {outcome.Ratio:0.0#####}"));
            return 0;
        }
        catch (InvalidOperationException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 2;
        }
    }

    [DllImport("kernel32.dll")]
    static extern bool AttachConsole(int processId);
}
