namespace Bloxstrap.Utility;

internal static class MultiInstance
{
    private const string Ready = @"Local\Ryven.PlayerSession.Ready";
    public const string Argument = "-ryven-player-session";

    public static bool Running()
    {
        using var self = Process.GetCurrentProcess();
        foreach (var player in Process.GetProcessesByName(App.RobloxPlayerAppName))
        {
            using (player)
            {
                try
                {
                    if (player.SessionId == self.SessionId)
                        return true;
                }
                catch (InvalidOperationException) { } // Player closed during enumeration.
            }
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
        var startup = Stopwatch.StartNew();
        while (!Running() && startup.Elapsed < TimeSpan.FromSeconds(60))
            Thread.Sleep(250);
        while (Running())
            Thread.Sleep(1000);
        ready.Reset();
        mutex.ReleaseMutex();
    }
}

