using System.ComponentModel;

namespace Bloxstrap.Utility;

internal sealed record PlayerInstance(int Id, DateTime Started, string Title)
{
    public string Details => $"PID {Id}   ·   Started {Started:g}";
    public string CloseLabel => $"Close {Title}, PID {Id}";

    public static PlayerInstance[] List(out int inaccessible)
    {
        inaccessible = 0;
        var rows = new List<PlayerInstance>();
        using var self = Process.GetCurrentProcess();
        foreach (var process in Process.GetProcessesByName(App.RobloxPlayerAppName))
        {
            using (process)
            {
                try
                {
                    if (process.SessionId != self.SessionId)
                        continue;
                    var title = process.MainWindowTitle;
                    rows.Add(new(process.Id, process.StartTime, string.IsNullOrWhiteSpace(title) ? "Roblox Player" : title));
                }
                catch (InvalidOperationException) { } // Player exited during refresh.
                catch (Win32Exception) { inaccessible++; }
            }
        }
        return rows.OrderBy(row => row.Started).ThenBy(row => row.Id).ToArray();
    }

    public bool RequestClose()
    {
        try
        {
            using var process = Process.GetProcessById(Id);
            using var self = Process.GetCurrentProcess();
            return process.StartTime == Started && process.SessionId == self.SessionId
                && process.ProcessName.Equals(App.RobloxPlayerAppName, StringComparison.OrdinalIgnoreCase)
                && process.CloseMainWindow();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }
}
