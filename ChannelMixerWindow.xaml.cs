using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Strix300Control.Services;

namespace Strix300Control;

public partial class ChannelMixerWindow : Window
{
    private readonly CoreAudioService _audio;
    private readonly DispatcherTimer _timer;
    private bool _suppress;

    public ChannelMixerWindow(CoreAudioService audio)
    {
        InitializeComponent();
        _audio = audio;
        Loaded += (_, _) =>
        {
            try
            {
                int dark = 1;
                DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref dark, sizeof(int));
            }
            catch { }
            Reload();
        };
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        _timer.Tick += (_, _) => Reload();
        Loaded += (_, _) => _timer.Start();
        Closed += (_, _) => _timer.Stop();
    }

    private void Reload()
    {
        var sessions = _audio.GetRenderSessions();
        SessionsPanel.Children.Clear();

        if (sessions.Count == 0)
        {
            SessionsPanel.Children.Add(new TextBlock
            {
                Text = "No active audio sessions on ROG Strix HS right now.",
                Foreground = (Brush)FindResource("TextSecondary"),
                FontSize = 12.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 24, 0, 24)
            });
            return;
        }

        _suppress = true;
        foreach (var s in sessions)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(145) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });

            var name = new TextBlock
            {
                Text = s.DisplayName,
                Foreground = (Brush)FindResource("TextPrimary"),
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 10, 0),
                ToolTip = $"{s.DisplayName} (PID {s.ProcessId})"
            };

            var pctText = new TextBlock
            {
                Text = s.Muted ? "MUT." : $"{(int)Math.Round(s.Volume * 100)}%",
                Foreground = (Brush)FindResource("TextSecondary"),
                FontSize = 11.5,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 8, 0)
            };

            var slider = new Slider
            {
                Minimum = 0,
                Maximum = 100,
                Value = s.Volume * 100.0,
                Style = (Style)FindResource("DarkSlider")
            };
            string id = s.Id;
            slider.ValueChanged += (_, e) =>
            {
                if (_suppress) return;
                _audio.SetSessionVolume(id, (float)(e.NewValue / 100.0));
                pctText.Text = $"{(int)Math.Round(e.NewValue)}%";
            };

            var muteBtn = new Button
            {
                Content = s.Muted ? "Muted" : "Mute",
                Style = (Style)FindResource("DarkButton"),
                Padding = new Thickness(8, 4, 8, 4),
                FontSize = 11.5,
                Background = s.Muted
                    ? (Brush)FindResource("AccentSoftBrush")
                    : (Brush)FindResource("BgCardElevated")
            };
            bool curMuted = s.Muted;
            muteBtn.Click += (_, _) =>
            {
                curMuted = !curMuted;
                _audio.SetSessionMute(id, curMuted);
                Reload();
            };

            Grid.SetColumn(name, 0);
            Grid.SetColumn(slider, 1);
            Grid.SetColumn(pctText, 2);
            Grid.SetColumn(muteBtn, 3);
            row.Children.Add(name);
            row.Children.Add(slider);
            row.Children.Add(pctText);
            row.Children.Add(muteBtn);

            SessionsPanel.Children.Add(row);
        }
        _suppress = false;
    }

    private void BtnRefresh_Click(object sender, RoutedEventArgs e) => Reload();
    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
}
