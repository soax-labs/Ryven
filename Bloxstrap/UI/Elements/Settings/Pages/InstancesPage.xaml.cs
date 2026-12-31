using System.Windows;
using System.Windows.Threading;

namespace Bloxstrap.UI.Elements.Settings.Pages;

public partial class InstancesPage
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private PlayerInstance[] _rows = Array.Empty<PlayerInstance>();

    public InstancesPage()
    {
        InitializeComponent();
        _timer.Tick += (_, _) =>
        {
            if (LaunchButton.IsEnabled && Window.GetWindow(this)?.WindowState != System.Windows.WindowState.Minimized)
                RefreshPlayers();
        };
        Loaded += (_, _) => { RefreshPlayers(); _timer.Start(); };
        Unloaded += (_, _) => _timer.Stop();
    }

    private void RefreshPlayers()
    {
        var rows = PlayerInstance.List(out int inaccessible);
        Summary.Text = rows.Length switch
        {
            0 => "No open windows",
            1 => "1 running instance",
            _ => $"{rows.Length} running instances"
        };
        if (inaccessible > 0)
            Summary.Text += $"  ·  {inaccessible} inaccessible";
        Mode.Text = App.Settings.Prop.MultiInstanceEnabled
            ? "Multi-instance is selected. Save to apply it to browser launches."
            : "Launch a separate Player here. For browser launches, enable multi-instance in Ryven settings.";
        ArrangeButton.IsEnabled = rows.Count(row => row.HasWindow) > 1;
        foreach (var row in rows)
            row.Sample(_rows.FirstOrDefault(old => old.Id == row.Id && old.Started == row.Started));
        if (_rows.Length == rows.Length && rows.Zip(_rows).All(pair => pair.First.Id == pair.Second.Id &&
            pair.First.Started == pair.Second.Started && pair.First.Title == pair.Second.Title))
        {
            for (int i = 0; i < rows.Length; i++)
                _rows[i].UpdateFrom(rows[i]);
        }
        else
            Players.ItemsSource = _rows = rows;
    }

    private async void Launch(object sender, RoutedEventArgs e)
    {
        var previous = _rows;
        LaunchButton.IsEnabled = false;
        Status.Text = "Waiting for a new Player window…";
        try
        {
            using var launcher = Process.Start(Paths.Process, "-player -multi");
            for (int i = 0; i < 45 && IsLoaded; i++)
            {
                await Task.Delay(1000);
                RefreshPlayers();
                var added = _rows.FirstOrDefault(row => !previous.Any(old => old.Id == row.Id && old.Started == row.Started));
                if (added != null && added.HasWindow)
                {
                    Status.Text = $"Player window opened · PID {added.Id}";
                    return;
                }
                if (launcher?.HasExited == true && added == null)
                    break;
            }
            Status.Text = "No new Player window detected. Check the launcher prompt or Diagnostics. If Player was opened outside Ryven, close it before starting multi-instance.";
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Status.Text = $"Launch failed. {ex.Message}";
        }
        finally { LaunchButton.IsEnabled = true; }
    }

    private void FocusOnly(object sender, RoutedEventArgs e)
    {
        var selected = (PlayerInstance)((FrameworkElement)sender).DataContext;
        if (!selected.Control("Focus"))
        {
            Status.Text = $"Could not focus PID {selected.Id}. Other windows were left alone.";
            return;
        }

        int failed = _rows.Count(row => row.HasWindow && row.Id != selected.Id && !row.Control("Minimize"));
        Status.Text = failed == 0 ? "" : $"Could not minimize {failed} other windows.";
    }

    private void ControlPlayer(object sender, RoutedEventArgs e)
    {
        var button = (System.Windows.Controls.Button)sender;
        var row = (PlayerInstance)button.DataContext;
        Status.Text = row.Control((string)button.Content) ? "" : $"Windows could not {button.Content.ToString()?.ToLowerInvariant()} PID {row.Id}.";
    }

    private async void Arrange(object sender, RoutedEventArgs e)
    {
        var handle = new System.Windows.Interop.WindowInteropHelper(Window.GetWindow(this)).Handle;
        var area = System.Windows.Forms.Screen.FromHandle(handle).WorkingArea;
        var windows = _rows.Where(row => row.HasWindow).ToArray();
        for (int i = 0; i < windows.Length; i++)
            windows[i].Control("Arrange", PlayerInstance.Tile(area, i, windows.Length));
        await Task.Delay(650);
        int failed = windows.Where((window, i) => !window.Control("CheckBounds", PlayerInstance.Tile(area, i, windows.Length))).Count();
        Status.Text = failed == 0 ? $"Arranged {windows.Length} windows." : $"{failed} window(s) did not fit. Roblox limits how small a window can be.";
    }

    private void ClosePlayer(object sender, RoutedEventArgs e)
    {
        var row = (PlayerInstance)((FrameworkElement)sender).DataContext;
        if (MessageBox.Show(Window.GetWindow(this), $"Close {row.Title}?\n{row.Details}\n\nThis will disconnect this session.",
            "Close Roblox Player", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
            return;

        Status.Text = row.RequestClose()
            ? $"Close requested for PID {row.Id}. Check Roblox for a confirmation prompt."
            : $"Could not close PID {row.Id}. It may have exited or have no available window.";
        RefreshPlayers();
    }
}
