using System.Globalization;
using System.Runtime.InteropServices;
using SnapProbe;

namespace SplitRatio;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        Desktop.EnableDpi();
        if (args is ["--motion-check"])
            return SeamMotion.Check();
        if (args is ["--release-check"])
            return PrintRelease();
        if (args is ["--check-behavior"])
            return CheckBehavior();
        if (args.Length == 2 && args[0] == "--apply-digit")
            return ApplyDigit(args[1]);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
        return 0;
    }

    static int PrintRelease()
    {
        AttachConsole(-1);
        var output = Console.OpenStandardOutput();
        Console.SetOut(new StreamWriter(output) { AutoFlush = true });
        var local = typeof(Program).Assembly.GetName().Version ?? new Version(0, 1, 2);
        var result = ReleaseCheck.Check(local, CancellationToken.None).GetAwaiter().GetResult();
        Console.WriteLine("release " + result.Kind);
        Console.WriteLine(result.Text);
        return 0;
    }

    static int CheckBehavior()
    {
        AttachConsole(-1);
        var output = Console.OpenStandardOutput();
        var error = Console.OpenStandardError();
        Console.SetOut(new StreamWriter(output) { AutoFlush = true });
        Console.SetError(new StreamWriter(error) { AutoFlush = true });
        return BehaviorCheck.Run();
    }

    static int ApplyDigit(string text)
    {
        AttachConsole(-1);
        var output = Console.OpenStandardOutput();
        var error = Console.OpenStandardError();
        Console.SetOut(new StreamWriter(output) { AutoFlush = true });
        Console.SetError(new StreamWriter(error) { AutoFlush = true });

        if (!TryIndex(text, out var index))
        {
            Console.Error.WriteLine("用法：Split-screen ratio --apply-digit <1-9|0|->。1 在最左，6 在正中，横线在最右。");
            return 1;
        }

        try
        {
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

    static bool TryIndex(string text, out int index)
    {
        if (text is "-" or "minus")
        {
            index = NumberRow.LastIndex;
            return true;
        }

        if (int.TryParse(text, out var key) && key is >= 0 and <= 9)
        {
            index = key == 0 ? 9 : key - 1;
            return true;
        }

        index = -1;
        return false;
    }

    [DllImport("kernel32.dll")]
    static extern bool AttachConsole(int processId);
}
