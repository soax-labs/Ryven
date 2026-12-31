namespace Bloxstrap.Utility;

internal static class MultiInstance
{
    private const string Ready = @"Local\Ryven.PlayerSession.Ready";
    public const string Argument = "-ryven-player-session";

    public static bool Running() => FindPlayer() != null;

    private static int? FindPlayer()
    {
        using var self = Process.GetCurrentProcess();
        int? running = null;
        foreach (var player in Process.GetProcessesByName(App.RobloxPlayerAppName))
        {
            using (player)
            {
                try
                {
                    if (running == null && player.SessionId == self.SessionId)
                        running = player.Id;
                }
                catch (InvalidOperationException) { } // Player closed during enumeration.
            }
        }
        return running;
    }

    public static bool WaitForWindow(int pid)
    {
        try
        {
            using var player = Process.GetProcessById(pid);
            var elapsed = Stopwatch.StartNew();
            while (elapsed.Elapsed < TimeSpan.FromSeconds(30))
            {
                player.Refresh();
                if (player.HasExited)
                    return false;
                if (player.MainWindowHandle != IntPtr.Zero)
                    return true;
                Thread.Sleep(250);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            App.Logger.WriteException("MultiInstance", ex);
        }
        return false;
    }

    public static bool Prepare()
    {
        using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, Ready);
        if (ready.WaitOne(0))
            return true;
        if (Running())
            return false;

        using var helper = Process.Start(Paths.Process, Argument);
        return helper != null && ready.WaitOne(TimeSpan.FromSeconds(8));
    }

    // The launching Ryven process exits before Player, so own the mutex on a separate process's main thread.
    public static void Hold()
    {
        using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, Ready, out bool noLauncher);
        if (noLauncher)
            return;
        using var mutex = new Mutex(true, "ROBLOX_singletonMutex", out bool created);
        if (!created)
            return;

        ready.Set();
        using var self = Process.GetCurrentProcess();
        var startup = Stopwatch.StartNew();
        while (!Running() && startup.Elapsed < TimeSpan.FromSeconds(60))
            Thread.Sleep(250);
        while (FindPlayer() is int pid)
        {
            try
            {
                using var player = Process.GetProcessById(pid);
                if (player.ProcessName == App.RobloxPlayerAppName && player.SessionId == self.SessionId)
                    player.WaitForExit();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { Thread.Sleep(1000); }
        }
        ready.Reset();
        mutex.ReleaseMutex();
    }
}

