using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Bloxstrap.UI.Elements.Controls;

public partial class NewYear : System.Windows.Controls.Grid
{
    private readonly DispatcherTimer _timer = new();
    private long? _preview;
    private int _dismissed;
    private bool _rendering, _muted, _playingPreview;
    private System.Media.SoundPlayer? _player;
    private double _audioOrigin;

    private void Frame(object? sender, EventArgs args) => Update(DateTimeOffset.Now);

    private void RenderFrames(bool active)
    {
        if (_rendering == active) return;
        _rendering = active;
        if (active) CompositionTarget.Rendering += Frame;
        else CompositionTarget.Rendering -= Frame;
    }

    private void ToggleSound(object sender, RoutedEventArgs e)
    {
        _muted = !_muted;
        SoundButton.Content = _muted ? "Unmute" : "Mute";
        Update(DateTimeOffset.Now);
    }

    private void Silence()
    {
        if (_player == null) return;
        _player.Stop();
        _player.Stream?.Dispose();
        _player.Dispose();
        _player = null;
    }

    internal static MemoryStream SoundFrom(double elapsed)
    {
        using var track = typeof(NewYear).Assembly.GetManifestResourceStream("Ryven.Midnight.wav")
            ?? throw new InvalidDataException("Missing midnight audio.");
        // Embedded PCM is 32 kHz stereo, 16-bit, with a standard 44-byte header.
        var header = new byte[44];
        track.ReadExactly(header);
        int offset = (int)(Math.Clamp(elapsed,0,22)*32000)*4;
        track.Position += offset;
        int remaining = (int)(track.Length-track.Position);
        BitConverter.TryWriteBytes(header.AsSpan(4),remaining+36);
        BitConverter.TryWriteBytes(header.AsSpan(40),remaining);
        var clip = new MemoryStream(44+remaining);
        clip.Write(header);
        track.CopyTo(clip);
        clip.Position = 0;
        return clip;
    }

    private void SyncSound(bool show, double seconds)
    {
        bool preview = _preview.HasValue;
        double origin = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency - seconds;
        if (!show || _muted || !IsLoaded || seconds >= 11.95)
        {
            Silence();
            return;
        }
        if (_player != null && preview == _playingPreview && Math.Abs(origin - _audioOrigin) < .4) return;
        Silence();
        try
        {
            _playingPreview = preview;
            _audioOrigin = origin;
            _player = new System.Media.SoundPlayer(SoundFrom(seconds+10));
            _player.Load();
            _player.Play();
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or InvalidDataException or TimeoutException)
        {
            App.Logger.WriteException("NewYear", ex);
            _muted = true;
            SoundButton.Content = "Unmute";
            Silence();
        }
    }

    public NewYear()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => Update(DateTimeOffset.Now);
    }

    private void Start(object sender, RoutedEventArgs e)
    {
        Clock.Margin = Tag as string == "compact" ? new Thickness(0,2,150,0) : new Thickness(0,39,30,0);
        Update(DateTimeOffset.Now);
        _timer.Start();
    }

    private void Stop(object sender, RoutedEventArgs e)
    {
        _timer.Stop();
        RenderFrames(false);
        Silence();
    }

    internal static DateTimeOffset Target(DateTimeOffset now)
    {
        var date = now.LocalDateTime;
        int year = date.Month == 1 && date.Day == 1 ? date.Year : date.Year + 1;
        return new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Local);
    }

    private void Preview(object sender, RoutedEventArgs e)
    {
        _preview = Stopwatch.GetTimestamp();
        Update(DateTimeOffset.Now);
    }

    private void Dismiss(object sender, RoutedEventArgs e)
    {
        if (_preview == null)
            _dismissed = Target(DateTimeOffset.Now).Year;
        _preview = null;
        Update(DateTimeOffset.Now);
    }

    private void Update(DateTimeOffset now)
    {
        var target = Target(now);
        double seconds = (now - target).TotalSeconds;
        bool live = seconds >= -10 && seconds < 12 && _dismissed != target.Year;
        if (live)
            _preview = null;
        bool animate = SystemParameters.ClientAreaAnimation && !App.Settings.Prop.ReduceMotion;
        if (_preview is long start)
        {
            double elapsed = Stopwatch.GetElapsedTime(start).TotalSeconds;
            if (elapsed >= 22)
                _preview = null;
            else
                seconds = elapsed - 10;
        }

        bool show = live || _preview != null;
        bool season = now.LocalDateTime.Month == 12 || seconds >= 0;
        RenderFrames(show && animate && IsLoaded);
        SyncSound(show, seconds);
        var interval = TimeSpan.FromMilliseconds(show ? 250 : seconds is >= -11 and < -10 ? 16 : season ? 250 : 30000);
        if (_timer.Interval != interval)
            _timer.Interval = interval;
        Clock.Visibility = season && !show ? Visibility.Visible : Visibility.Collapsed;
        if (show && Showcase.Visibility != Visibility.Visible && animate)
            Showcase.BeginAnimation(OpacityProperty, new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(300)) { FillBehavior = FillBehavior.Stop });
        Showcase.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (!show)
        {
            if (!season) return;
            var left = TimeSpan.FromSeconds(Math.Ceiling(-seconds));
            Caption.Text = seconds < 0 ? $"New Year {target.Year}" : $"Happy {target.Year}!";
            Remaining.Text = seconds < 0 ? $"{left.Days}d {left.Hours:00}:{left.Minutes:00}:{left.Seconds:00}" : "Replay";
            return;
        }

        PreviewLabel.Visibility = _preview != null ? Visibility.Visible : Visibility.Collapsed;
        bool done = seconds >= 7;
        Countdown.Visibility = done ? Visibility.Collapsed : Visibility.Visible;
        if (done && Signoff.Visibility != Visibility.Visible && animate)
            Bloxstrap.UI.Utility.Motion.Reveal(Signoff, true);
        Signoff.Visibility = done ? Visibility.Visible : Visibility.Collapsed;
        Greeting.Text = seconds < 0 ? $"Until {target.Year}" : "Happy New Year";
        string text = seconds < 0 ? Math.Ceiling(-seconds).ToString() : target.Year.ToString();
        if (Number.Text != text)
        {
            Number.Text = text;
            if (animate)
            {
                var scale = new ScaleTransform();
                Number.RenderTransform = scale;
                var pop = new DoubleAnimation(.86, 1, TimeSpan.FromMilliseconds(420))
                    { EasingFunction = new BackEase { Amplitude = .38, EasingMode = EasingMode.EaseOut } };
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
            }
        }
        Sky.Draw(animate ? seconds : seconds < 0 ? -5 : 1.3);
    }
}
