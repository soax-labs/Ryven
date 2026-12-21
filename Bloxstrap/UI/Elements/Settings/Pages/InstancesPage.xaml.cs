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
        _timer.Tick += (_, _) => RefreshPlayers();
        Loaded += (_, _) => { RefreshPlayers(); _timer.Start(); };
        Unloaded += (_, _) => _timer.Stop();
    }

    private void RefreshPlayers()
    {
        var rows = PlayerInstance.List(out int inaccessible);
        Summary.Text = rows.Length switch
        {
            0 => "No Roblox Players found",
            1 => "1 running instance",
            _ => $"{rows.Length} running instances"
        };
        if (inaccessible > 0)
            Summary.Text += $"  ·  {inaccessible} inaccessible";
        if (!_rows.SequenceEqual(rows))
            Players.ItemsSource = _rows = rows;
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
