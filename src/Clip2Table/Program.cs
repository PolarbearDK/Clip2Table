using Clip2Table.Core.Settings;
using Clip2Table.Updates;

namespace Clip2Table;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // After a self-update the previous version is still exiting; wait for it to let go of the lock.
        var justUpdated = args.Contains(AppUpdater.AfterUpdateArgument);
        using var mutex = new Mutex(false, @"Local\Clip2Table.SingleInstance");
        bool owned;
        try
        {
            owned = mutex.WaitOne(justUpdated ? TimeSpan.FromSeconds(30) : TimeSpan.Zero);
        }
        catch (AbandonedMutexException)
        {
            // The previous holder exited without releasing it; we own it now.
            owned = true;
        }

        if (!owned)
        {
            return;
        }

        try
        {
            ApplicationConfiguration.Initialize();
            using var context = new TrayApplicationContext(new SettingsStore(SettingsStore.DefaultPath), justUpdated);
            Application.Run(context);
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }
}
