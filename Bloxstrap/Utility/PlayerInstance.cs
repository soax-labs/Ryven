using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Drawing;

namespace Bloxstrap.Utility;

internal sealed record PlayerInstance(int Id, DateTime Started, string Title) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public bool HasWindow { get; private set; }

    public void UpdateFrom(PlayerInstance current)
    {
        _sample = current._sample;
        _cpu = current._cpu;
        HasWindow = current.HasWindow;
        Usage = current.Usage;
        PropertyChanged?.Invoke(this, new(nameof(Usage)));
    }
    public string Details => $"PID {Id}   ·   Started {Started:T}";
    public string Usage { get; private set; } = "";
    private TimeSpan _cpu;
    private long _sample;
    private long _ram;

    public void Sample(PlayerInstance? previous)
    {
        string cpu = "…";
        if (previous != null && _sample > previous._sample)
        {
            double load = (_cpu - previous._cpu).TotalSeconds /
                (Stopwatch.GetElapsedTime(previous._sample, _sample).TotalSeconds * Environment.ProcessorCount);
            cpu = Math.Clamp(load, 0, 1).ToString("P1");
        }
        var elapsed = DateTime.Now - Started;
        Usage = $"CPU {cpu}   ·   RAM {_ram / 1048576:N0} MB   ·   {(int)elapsed.TotalHours}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
    }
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
                    rows.Add(new(process.Id, process.StartTime, string.IsNullOrWhiteSpace(title) ? "Roblox Player" : title)
                    {
                        HasWindow = process.MainWindowHandle != IntPtr.Zero,
                        _cpu = process.TotalProcessorTime,
                        _sample = Stopwatch.GetTimestamp(),
                        _ram = process.WorkingSet64
                    });
                }
                catch (InvalidOperationException) { } // Player exited during refresh.
                catch (Win32Exception) { inaccessible++; }
            }
        }
        return rows.OrderBy(row => row.Started).ThenBy(row => row.Id).ToArray();
    }

    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out WindowBounds rect);
    [StructLayout(LayoutKind.Sequential)]
    private struct WindowBounds { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern bool ShowWindowAsync(IntPtr window, int command);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);

    internal static Rectangle Tile(Rectangle area, int index, int count)
    {
        // shortcut: 816 px is the observed Player minimum here, remeasure if Roblox changes window constraints.
        int columns = Math.Min((int)Math.Ceiling(Math.Sqrt(count)), Math.Max(1, area.Width / 816));
        int rows = (count + columns - 1) / columns;
        int row = index / columns, col = index % columns;
        int slots = Math.Min(columns, count - row * columns);
        return Rectangle.FromLTRB(area.Left + area.Width * col / slots, area.Top + area.Height * row / rows,
            area.Left + area.Width * (col + 1) / slots, area.Top + area.Height * (row + 1) / rows);
    }

    public bool RequestClose() => Control("Close");

    public bool Control(string action, Rectangle bounds = default)
    {
        try
        {
            using var process = Process.GetProcessById(Id);
            using var self = Process.GetCurrentProcess();
            if (process.StartTime != Started || process.SessionId != self.SessionId ||
                !process.ProcessName.Equals(App.RobloxPlayerAppName, StringComparison.OrdinalIgnoreCase))
                return false;
            var window = process.MainWindowHandle;
            if (window == IntPtr.Zero)
                return false;
            switch (action)
            {
                case "Close": return process.CloseMainWindow();
                case "Minimize": return ShowWindowAsync(window, 6);
                case "Restore": return ShowWindowAsync(window, 9);
                case "Focus":
                    ShowWindowAsync(window, 9);
                    return SetForegroundWindow(window);
                case "CheckBounds":
                    return GetWindowRect(window, out var actual) && actual.Left >= bounds.Left && actual.Top >= bounds.Top
                        && actual.Right <= bounds.Right && actual.Bottom <= bounds.Bottom;
                case "Arrange":
                    ShowWindowAsync(window, 9);
                    return SetWindowPos(window, IntPtr.Zero, bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x4014);
                default: return false;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return false;
        }
    }
}
