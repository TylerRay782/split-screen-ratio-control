using System.Runtime.InteropServices;

namespace SplitRatio;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        Desktop.EnableDpi();
        if (args is ["--check-choice"])
            return RunCheck(ChoiceCheck.Run);
        if (args is ["--self-test"])
            return RunCheck(SelfTest.Run);
        if (args is ["--check-behavior"])
            return RunCheck(BehaviorCheck.Run);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (!Instance.TryOwn())
        {
            Instance.NotifyAlreadyRunning();
            return 0;
        }

        Application.Run(new Host());
        return 0;
    }

    static int RunCheck(Func<int> check)
    {
        AttachConsole(-1);
        var output = Console.OpenStandardOutput();
        var error = Console.OpenStandardError();
        Console.SetOut(new StreamWriter(output) { AutoFlush = true });
        Console.SetError(new StreamWriter(error) { AutoFlush = true });
        return check();
    }

    [DllImport("kernel32.dll")]
    static extern bool AttachConsole(int processId);
}
