namespace Caffeine;

internal static class Program
{
    private const string SingleInstanceMutexName = @"Local\Caffeine.SingleInstance";

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        using var instanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            MessageBox.Show(
                "Caffeine is already running in the system tray.",
                "Caffeine",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        using var context = new TrayApplicationContext();
        Application.Run(context);
    }
}
