using Bloxstrap.AppData;
using Bloxstrap.Integrations;
using Bloxstrap.Models;

using Application = System.Windows.Application;

namespace Bloxstrap
{
    public class Watcher : IDisposable
    {
        private readonly InterProcessLock _lock;
        private readonly InterProcessLock? _presence;

        private readonly WatcherData? _watcherData;
        
        private readonly NotifyIconWrapper? _notifyIcon;

        public readonly ActivityWatcher? ActivityWatcher;

        public readonly DiscordRichPresence? RichPresence;

        public Watcher()
        {
            const string LOG_IDENT = "Watcher";

            string? watcherDataArg = App.LaunchSettings.WatcherFlag.Data;

            if (String.IsNullOrEmpty(watcherDataArg))
            {
#if DEBUG
                string path = new RobloxPlayerData().ExecutablePath;
                if (!File.Exists(path))
                    throw new ApplicationException("Roblox player is not been installed");

                using var gameClientProcess = Process.Start(path);

                _watcherData = new() { ProcessId = gameClientProcess.Id };
#else
                throw new Exception("Watcher data not specified");
#endif
            }
            else
            {
                _watcherData = JsonSerializer.Deserialize<WatcherData>(Encoding.UTF8.GetString(Convert.FromBase64String(watcherDataArg)));
            }

            if (_watcherData is null)
                throw new Exception("Watcher data is invalid");

            _lock = new InterProcessLock($"Watcher-{_watcherData.ProcessId}");
            if (!_lock.IsAcquired)
                return;
            App.Logger.WriteLine(LOG_IDENT, $"Tracking Player PID {_watcherData.ProcessId}");

            if (App.Settings.Prop.EnableActivityTracking)
            {
                ActivityWatcher = new(_watcherData.LogFile);

                if (App.Settings.Prop.UseDisableAppPatch)
                {
                    ActivityWatcher.OnAppClose += delegate
                    {
                        App.Logger.WriteLine(LOG_IDENT, "Received desktop app exit, closing Roblox");
                        using var process = Process.GetProcessById(_watcherData.ProcessId);
                        process.CloseMainWindow();
                    };
                }

                if (App.Settings.Prop.UseDiscordRichPresence)
                {
                    _presence = new InterProcessLock("DiscordPresence");
                    if (_presence.IsAcquired)
                        RichPresence = new(ActivityWatcher);
                }
            }

            _notifyIcon = new(this);
        }

        public void KillRobloxProcess() => CloseProcess(_watcherData!.ProcessId, true);

        public void CloseProcess(int pid, bool force = false)
        {
            const string LOG_IDENT = "Watcher::CloseProcess";

            try
            {
                using var process = Process.GetProcessById(pid);

                App.Logger.WriteLine(LOG_IDENT, $"Killing process '{process.ProcessName}' (pid={pid}, force={force})");

                if (process.HasExited)
                {
                    App.Logger.WriteLine(LOG_IDENT, $"PID {pid} has already exited");
                    return;
                }

                if (force)
                    process.Kill();
                else
                    process.CloseMainWindow();
            }
            catch (Exception ex)
            {
                App.Logger.WriteLine(LOG_IDENT, $"PID {pid} could not be closed");
                App.Logger.WriteException(LOG_IDENT, ex);
            }
        }

        public async Task Run()
        {
            if (!_lock.IsAcquired || _watcherData is null)
                return;

            ActivityWatcher?.Start();

            while (true)
            {
                try
                {
                    using var player = Process.GetProcessById(_watcherData.ProcessId);
                    if (player.ProcessName != App.RobloxPlayerAppName)
                        break;
                    await player.WaitForExitAsync();
                    break;
                }
                catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
                {
                    break;
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    // Fall back to PID checks if Windows denies synchronization access.
                    await Task.Delay(2000);
                }
            }
            if (_watcherData.AutoclosePids is not null)
            {
                foreach (int pid in _watcherData.AutoclosePids)
                    CloseProcess(pid);
            }

            // put the frame rate back if Roblox saved a different one on exit, so it sticks for any launch
            if (!MultiInstance.Running())
                Bloxstrap.Utility.RobloxFramerate.Apply();

            if (App.LaunchSettings.TestModeFlag.Active)
                Process.Start(Paths.Process, "-settings -testmode");
            else
                OfferRejoin();
        }

        /// <summary>
        /// After Roblox closes, offer to rejoin the server the user was in (disconnects, crashes, or quitting by accident)
        /// </summary>
        private void OfferRejoin()
        {
            if (!App.Settings.Prop.ShowRejoinPrompt || ActivityWatcher is null)
                return;

            // still "in game" means Roblox closed without a clean leave, e.g. a crash; otherwise use the last server left
            ActivityData? game = ActivityWatcher.InGame ? ActivityWatcher.Data : ActivityWatcher.History.FirstOrDefault();

            if (game is null || game.PlaceId == 0)
                return;

            // a server left long before Roblox closed isn't worth asking about
            if (game.TimeLeft is DateTime left && DateTime.Now - left > TimeSpan.FromMinutes(2))
                return;

            Application.Current.Dispatcher.Invoke(() => new UI.Elements.Dialogs.RejoinDialog(game).ShowDialog());
        }

        public void Dispose()
        {
            App.Logger.WriteLine("Watcher::Dispose", "Disposing Watcher");

            _notifyIcon?.Dispose();
            RichPresence?.Dispose();

            GC.SuppressFinalize(this);
        }
    }
}
