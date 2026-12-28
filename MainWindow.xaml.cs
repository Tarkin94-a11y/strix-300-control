using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Strix300Control.Models;
using Strix300Control.Services;

namespace Strix300Control;

public partial class MainWindow : Window
{
    private const int HotkeyIdMicMute = 0x3001;
    private const uint ModControl = 0x0002;
    private const uint ModAlt = 0x0001;
    private const uint VkM = 0x4D;
    private const int WmHotkey = 0x0312;

    private readonly SettingsService _settingsService = new();
    private readonly CoreAudioService _audioService = new();
    private readonly HeadsetHidService _hidService = new();
    private readonly EqualizerApoService _eqService = new();
    private readonly DriverDiagnosticsService _diagService = new();
    private readonly MicMonitorService _micMonitor = new();

    private readonly AppSettings _settings;
    private readonly DispatcherTimer _meterTimer;
    private readonly DispatcherTimer _hidTimer;

    private System.Windows.Forms.NotifyIcon? _trayIcon;
    private System.Windows.Forms.ToolStripMenuItem? _trayMicItem;
    private System.Windows.Forms.ToolStripMenuItem? _trayRenderItem;
    private System.Drawing.Icon? _iconActive;
    private System.Drawing.Icon? _iconMuted;
    private System.Drawing.Icon? _iconOffline;

    private HidDeviceInfo _cachedHid = new();
    private HeadsetSnapshot? _lastSnapshot;
    private DriverStatusReport? _lastReport;

    private readonly Slider[] _eqSliders = new Slider[10];
    private readonly TextBlock[] _eqValueLabels = new TextBlock[10];
    private readonly Dictionary<string, Button> _presetButtons = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Brush OnlineBgBrush = CreateFrozenBrush(20, 38, 32);
    private static readonly Brush OnlineBorderBrush = CreateFrozenBrush(38, 120, 88);
    private static readonly Brush OfflineBgBrush = CreateFrozenBrush(42, 30, 18);
    private static readonly Brush OfflineBorderBrush = CreateFrozenBrush(140, 96, 36);

    private bool _suppressUiEvents;
    private bool _allowExit;
    private bool _hotkeyRegistered;
    private int _lastTrayState = -1;
    private bool? _lastConnectedVisual;
    private string _lastTrayTip = string.Empty;
    private double _smoothL, _smoothR, _smoothMic;

    private static Brush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var br = new SolidColorBrush(Color.FromRgb(r, g, b));
        br.Freeze();
        return br;
    }

    public MainWindow(bool startMinimized)
    {
        InitializeComponent();

        _settings = _settingsService.Load();
        _settings.ActiveEqPreset = MapLegacyPresetName(_settings.ActiveEqPreset);
        Icon = IconFactory.CreateWindowIcon();

        BuildEqUi();
        InitSettingsUi();
        InitTrayIcon();

        _meterTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(45) };
        _meterTimer.Tick += (_, _) => PollAudio();

        _hidTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _hidTimer.Tick += (_, _) => RefreshHidAndDiagLight();

        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
        Closed += MainWindow_Closed;

        RefreshHidAndDiagLight();
        PollAudio();
        _ = RefreshDiagnosticsAsync();

        if (startMinimized)
        {
            Hide();
        }
    }

    private static string MapLegacyPresetName(string name) => name switch
    {
        "Hry" => "Gaming",
        "FPS (kroky)" => "FPS (Footsteps)",
        "Hudba" => "Music",
        "Film" => "Movie",
        "Komunikace" => "Voice",
        "Vlastní" => "Custom",
        _ => name
    };

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        EnableDarkTitleBar();
        AttachHotkeyHook();
        UpdateHotkeyRegistration();
        _meterTimer.Start();
        _hidTimer.Start();
    }

    private void EnableDarkTitleBar()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int dark = 1;
            DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
        }
        catch { /* Older Windows versions silently ignore */ }
    }

    private void AttachHotkeyHook()
    {
        var source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        source?.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyIdMicMute)
        {
            var next = _audioService.ToggleCaptureMute();
            if (next.HasValue)
            {
                TxtFooter.Text = next.Value ? "Microphone muted (Ctrl+Alt+M)" : "Microphone active (Ctrl+Alt+M)";
            }
            PollAudio();
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void UpdateHotkeyRegistration()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        if (_hotkeyRegistered)
        {
            UnregisterHotKey(hwnd, HotkeyIdMicMute);
            _hotkeyRegistered = false;
        }

        if (_settings.GlobalMicHotkeyEnabled)
        {
            _hotkeyRegistered = RegisterHotKey(hwnd, HotkeyIdMicMute, ModControl | ModAlt, VkM);
        }
    }

    private void InitSettingsUi()
    {
        _suppressUiEvents = true;
        ChkMinToTray.IsChecked = _settings.MinimizeToTrayOnClose;
        ChkHotkey.IsChecked = _settings.GlobalMicHotkeyEnabled;
        ChkStartup.IsChecked = _settingsService.IsRunAtStartupEnabled();
        ChkEqEnabled.IsChecked = _settings.EqEnabled;
        SliderPreamp.Value = Math.Clamp(_settings.PreampDb, -12, 6);
        TxtPreamp.Text = $"{SliderPreamp.Value:0.0} dB";

        var bands = _settings.LastAppliedEqBands;
        for (int i = 0; i < 10; i++)
        {
            double val = i < bands.Length ? Math.Clamp(bands[i], -12, 12) : 0;
            _eqSliders[i].Value = val;
            _eqValueLabels[i].Text = FormatDbShort(val);
        }

        HighlightPresetButton(_settings.ActiveEqPreset);
        UpdateEqStatusBanner();
        _suppressUiEvents = false;
    }

    private void InitTrayIcon()
    {
        _iconActive = IconFactory.CreateTrayIcon(connected: true, micMuted: false);
        _iconMuted = IconFactory.CreateTrayIcon(connected: true, micMuted: true);
        _iconOffline = IconFactory.CreateTrayIcon(connected: false, micMuted: false);

        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Open Strix 300 Control", null, (_, _) => Dispatcher.BeginInvoke(RestoreFromTray));
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());

        _trayRenderItem = new System.Windows.Forms.ToolStripMenuItem("Mute audio", null, (_, _) =>
        {
            _audioService.ToggleRenderMute();
            Dispatcher.BeginInvoke(() => PollAudio());
        });
        _trayMicItem = new System.Windows.Forms.ToolStripMenuItem("Mute microphone", null, (_, _) =>
        {
            _audioService.ToggleCaptureMute();
            Dispatcher.BeginInvoke(() => PollAudio());
        });
        menu.Items.Add(_trayRenderItem);
        menu.Items.Add(_trayMicItem);
        menu.Items.Add("Set headset as default", null, (_, _) => Dispatcher.BeginInvoke(SetBothDefault));
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Dispatcher.BeginInvoke(ExitApplication));

        _trayIcon = new System.Windows.Forms.NotifyIcon
        {
            Icon = _iconOffline,
            Text = "Strix 300 Control",
            ContextMenuStrip = menu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => Dispatcher.BeginInvoke(RestoreFromTray);
    }

    public void RestoreFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _allowExit = true;
        Close();
    }

    private void SetBothDefault()
    {
        if (_lastSnapshot?.RenderEndpointId is not null)
            _audioService.SetDefaultEndpoint(_lastSnapshot.RenderEndpointId);
        if (_lastSnapshot?.CaptureEndpointId is not null)
            _audioService.SetDefaultEndpoint(_lastSnapshot.CaptureEndpointId);
        PollAudio(forceDiscovery: true);
    }

    private void PollAudio(bool forceDiscovery = false)
    {
        var snap = _audioService.ReadSnapshot(_cachedHid, forceDiscovery);
        _lastSnapshot = snap;

        _suppressUiEvents = true;

        // Connection badge (cached frozen brushes, only updated on state change)
        if (_lastConnectedVisual != snap.UsbConnected)
        {
            _lastConnectedVisual = snap.UsbConnected;
            if (snap.UsbConnected)
            {
                TxtConnection.Text = "Connected";
                DotConnection.Fill = (Brush)FindResource("OkBrush");
                BadgeConnection.Background = OnlineBgBrush;
                BadgeConnection.BorderBrush = OnlineBorderBrush;
            }
            else
            {
                TxtConnection.Text = "Disconnected";
                DotConnection.Fill = (Brush)FindResource("WarnBrush");
                BadgeConnection.Background = OfflineBgBrush;
                BadgeConnection.BorderBrush = OfflineBorderBrush;
            }
        }

        // Playback
        TxtRenderName.Text = snap.RenderAvailable ? snap.RenderName : "Device disconnected";
        TxtRenderFormat.Text = snap.RenderAvailable ? $"Format: {snap.RenderFormat}" : "Connect your headset via USB cable";
        SliderRenderVol.IsEnabled = snap.RenderAvailable;
        BtnMuteRender.IsEnabled = snap.RenderAvailable;
        BtnSetDefaultRender.IsEnabled = snap.RenderAvailable && !snap.RenderIsDefault;
        BadgeRenderDefault.Visibility = snap.RenderIsDefault ? Visibility.Visible : Visibility.Collapsed;
        BtnSetDefaultRender.Visibility = snap.RenderIsDefault ? Visibility.Collapsed : Visibility.Visible;

        if (snap.RenderAvailable)
        {
            int pct = (int)Math.Round(snap.RenderVolume * 100);
            if (!SliderRenderVol.IsMouseCaptureWithin)
                SliderRenderVol.Value = pct;
            TxtRenderVol.Text = snap.RenderMuted ? "MUTED" : $"{pct} %";
            TxtRenderDb.Text = $"{snap.RenderVolumeDb:0.0} dB";
            BtnMuteRender.Content = snap.RenderMuted ? "Muted" : "Audio on";
            BtnMuteRender.Background = snap.RenderMuted
                ? (Brush)FindResource("AccentSoftBrush")
                : (Brush)FindResource("BgCardElevated");
        }
        else
        {
            TxtRenderVol.Text = "—";
            TxtRenderDb.Text = "—";
        }

        // Capture
        TxtCaptureName.Text = snap.CaptureAvailable ? snap.CaptureName : "Microphone disconnected";
        TxtCaptureFormat.Text = snap.CaptureAvailable ? $"Format: {snap.CaptureFormat}" : "—";
        SliderCaptureVol.IsEnabled = snap.CaptureAvailable;
        BtnMuteCapture.IsEnabled = snap.CaptureAvailable;
        ChkMicMonitor.IsEnabled = snap.CaptureAvailable && snap.RenderAvailable;
        BtnSetDefaultCapture.IsEnabled = snap.CaptureAvailable && !snap.CaptureIsDefault;
        BadgeCaptureDefault.Visibility = snap.CaptureIsDefault ? Visibility.Visible : Visibility.Collapsed;
        BtnSetDefaultCapture.Visibility = snap.CaptureIsDefault ? Visibility.Collapsed : Visibility.Visible;

        if (snap.CaptureAvailable)
        {
            int pct = (int)Math.Round(snap.CaptureVolume * 100);
            if (!SliderCaptureVol.IsMouseCaptureWithin)
                SliderCaptureVol.Value = pct;
            TxtCaptureVol.Text = snap.CaptureMuted ? "MUTED" : $"{pct} %";
            TxtCaptureDb.Text = $"{snap.CaptureVolumeDb:0.0} dB";
            BtnMuteCapture.Content = snap.CaptureMuted ? "Muted" : "Mic on";
            BtnMuteCapture.Background = snap.CaptureMuted
                ? (Brush)FindResource("AccentSoftBrush")
                : (Brush)FindResource("BgCardElevated");
        }
        else
        {
            TxtCaptureVol.Text = "—";
            TxtCaptureDb.Text = "—";
            if (_micMonitor.IsRunning)
            {
                _micMonitor.Stop();
                ChkMicMonitor.IsChecked = false;
            }
        }

        // Smooth meters
        _smoothL = SmoothPeak(_smoothL, snap.RenderMuted ? 0 : snap.RenderPeakLeft);
        _smoothR = SmoothPeak(_smoothR, snap.RenderMuted ? 0 : snap.RenderPeakRight);
        _smoothMic = SmoothPeak(_smoothMic, snap.CaptureMuted ? 0 : snap.CapturePeak);

        UpdateMeterBar(MeterRenderL, _smoothL);
        UpdateMeterBar(MeterRenderR, _smoothR);
        UpdateMeterBar(MeterCapture, _smoothMic);

        // Tray icon sync
        int trayState = !snap.UsbConnected ? 0 : (snap.CaptureMuted ? 2 : 1);
        if (_trayIcon is not null && trayState != _lastTrayState)
        {
            _lastTrayState = trayState;
            _trayIcon.Icon = trayState switch
            {
                1 => _iconActive,
                2 => _iconMuted,
                _ => _iconOffline
            };
        }
        if (_trayIcon is not null)
        {
            string tip = snap.UsbConnected
                ? $"Strix 300: {(int)Math.Round(snap.RenderVolume * 100)}% | Mic: {(snap.CaptureMuted ? "MUTED" : $"{(int)Math.Round(snap.CaptureVolume * 100)}%")}"
                : "Strix 300: Disconnected";
            if (tip.Length > 63) tip = tip[..63];
            if (!string.Equals(tip, _lastTrayTip, StringComparison.Ordinal))
            {
                _lastTrayTip = tip;
                _trayIcon.Text = tip;
            }
        }
        if (_trayRenderItem is not null)
            _trayRenderItem.Text = snap.RenderMuted ? "Unmute audio" : "Mute audio";
        if (_trayMicItem is not null)
            _trayMicItem.Text = snap.CaptureMuted ? "Unmute microphone" : "Mute microphone";

        _suppressUiEvents = false;
    }

    private static double SmoothPeak(double prev, float raw) =>
        raw > prev ? raw : Math.Max(0, prev * 0.78 - 0.005);

    private void UpdateMeterBar(Border bar, double level)
    {
        if (bar.Parent is not Border container) return;
        double maxW = container.ActualWidth;
        if (maxW <= 1) return;
        bar.Width = Math.Clamp(level, 0, 1) * maxW;
        bar.Background = level > 0.88
            ? (Brush)FindResource("AccentBrush")
            : level > 0.68
                ? (Brush)FindResource("WarnBrush")
                : (Brush)FindResource("OkBrush");
    }

    private void RefreshHidAndDiagLight()
    {
        _cachedHid = _hidService.QueryDevice();
        if (_cachedHid.Found)
        {
            TxtHidFound.Text = "Detected (active)";
            TxtHidFound.Foreground = (Brush)FindResource("OkBrush");
            TxtHidMfg.Text = _cachedHid.Manufacturer;
            TxtHidProd.Text = _cachedHid.Product;
            TxtHidUsage.Text = $"0x{_cachedHid.UsagePage:X4} / 0x{_cachedHid.Usage:X4} (Consumer Control)";
            TxtHidLengths.Text = $"In: {_cachedHid.InputLength} B · Out: {_cachedHid.OutputLength} B · Feature: {_cachedHid.FeatureLength} B";
            TxtHidPath.Text = _cachedHid.DevicePath;
        }
        else
        {
            TxtHidFound.Text = "Not found";
            TxtHidFound.Foreground = (Brush)FindResource("WarnBrush");
            TxtHidMfg.Text = "—";
            TxtHidProd.Text = "—";
            TxtHidUsage.Text = "—";
            TxtHidLengths.Text = "—";
            TxtHidPath.Text = "—";
        }
    }

    private async Task RefreshDiagnosticsAsync()
    {
        var report = await Task.Run(() => _diagService.Inspect());
        _lastReport = report;

        TxtDiagAudio.Text = report.UsingMicrosoftUsbAudio
            ? $"{report.AudioDriverName} — Microsoft {report.AudioDriverVersion} (clean Plug & Play driver)"
            : $"{report.AudioDriverName} — {report.AudioDriverProvider} {report.AudioDriverVersion}";
        TxtDiagAudio.Foreground = report.UsingMicrosoftUsbAudio
            ? (Brush)FindResource("OkBrush")
            : (Brush)FindResource("TextPrimary");

        TxtDiagSavitech.Text = report.SavitechApoInfo;
        TxtDiagSavitech.Foreground = report.SavitechApoAttached
            ? (Brush)FindResource("WarnBrush")
            : (Brush)FindResource("OkBrush");

        TxtDiagFm.Text = report.ForteMediaApoInfo;
        TxtDiagFm.Foreground = report.ForteMediaApoAttached
            ? (Brush)FindResource("WarnBrush")
            : (Brush)FindResource("OkBrush");

        TxtDiagHid.Text = report.RogAudioHidInfo;
        TxtDiagHid.Foreground = report.RogAudioHidInfPresent
            ? (Brush)FindResource("WarnBrush")
            : (Brush)FindResource("OkBrush");

        var sb = new StringBuilder();
        var runningServices = report.ArmouryServices.Where(s => s.Status == "Running").ToList();
        if (runningServices.Count == 0 && report.ArmouryProcesses.Count == 0)
        {
            sb.Append("No Armoury Crate services or processes running. System is clean.");
        }
        else
        {
            if (runningServices.Count > 0)
            {
                sb.AppendLine("Running services: " + string.Join(", ", runningServices.Select(s => $"{s.Name} ({s.StartType})")));
            }
            if (report.ArmouryProcesses.Count > 0)
            {
                sb.Append("Running processes: " + string.Join(", ", report.ArmouryProcesses));
            }
        }
        TxtDiagServices.Text = sb.ToString().TrimEnd();
    }

    private void BuildEqUi()
    {
        WrapPresets.Children.Clear();
        _presetButtons.Clear();

        foreach (var preset in EqPreset.BuiltIn)
        {
            var btn = new Button
            {
                Content = preset.Name,
                ToolTip = preset.Description,
                Style = (Style)FindResource("DarkButton"),
                Padding = new Thickness(11, 5, 11, 5),
                Margin = new Thickness(0, 0, 6, 6),
                Tag = preset
            };
            btn.Click += PresetButton_Click;
            WrapPresets.Children.Add(btn);
            _presetButtons[preset.Name] = btn;
        }

        GridEqBands.Children.Clear();
        for (int i = 0; i < 10; i++)
        {
            var col = new Grid();
            col.RowDefinitions.Add(new RowDefinition { Height = new GridLength(22) });
            col.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            col.RowDefinitions.Add(new RowDefinition { Height = new GridLength(22) });

            var valLabel = new TextBlock
            {
                Text = "0",
                FontSize = 11,
                Foreground = (Brush)FindResource("TextPrimary"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var slider = new Slider
            {
                Style = (Style)FindResource("EqVerticalSlider"),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 4),
                Tag = i
            };
            slider.ValueChanged += EqSlider_ValueChanged;
            var freqLabel = new TextBlock
            {
                Text = EqPreset.FrequencyLabels[i],
                FontSize = 11,
                Foreground = (Brush)FindResource("TextSecondary"),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            Grid.SetRow(valLabel, 0);
            Grid.SetRow(slider, 1);
            Grid.SetRow(freqLabel, 2);
            col.Children.Add(valLabel);
            col.Children.Add(slider);
            col.Children.Add(freqLabel);

            _eqSliders[i] = slider;
            _eqValueLabels[i] = valLabel;
            GridEqBands.Children.Add(col);
        }
    }

    private void UpdateEqStatusBanner()
    {
        bool installed = _eqService.IsInstalled;
        if (installed)
        {
            TxtEqStatus.Text = "Equalizer APO is installed and ready.";
            TxtEqStatus.Foreground = (Brush)FindResource("OkBrush");
            BtnDownloadEqApo.Visibility = Visibility.Collapsed;
            ChkEqEnabled.IsEnabled = true;
        }
        else
        {
            TxtEqStatus.Text = "Equalizer APO is not installed yet (optional).";
            TxtEqStatus.Foreground = (Brush)FindResource("TextPrimary");
            BtnDownloadEqApo.Visibility = Visibility.Visible;
            ChkEqEnabled.IsEnabled = false;
        }
    }

    private void HighlightPresetButton(string activeName)
    {
        foreach (var (name, btn) in _presetButtons)
        {
            bool active = string.Equals(name, activeName, StringComparison.OrdinalIgnoreCase);
            btn.Background = active
                ? (Brush)FindResource("AccentSoftBrush")
                : (Brush)FindResource("BgCardElevated");
            btn.BorderBrush = active
                ? (Brush)FindResource("AccentBrush")
                : (Brush)FindResource("BorderSubtle");
        }
    }

    private void ApplyEqToApo()
    {
        var bands = _eqSliders.Select(s => s.Value).ToArray();
        _settings.PreampDb = SliderPreamp.Value;
        _settings.LastAppliedEqBands = bands;
        _settings.EqEnabled = ChkEqEnabled.IsChecked == true;
        _settingsService.Save(_settings);

        if (_eqService.IsInstalled)
        {
            TxtEqApplyMessage.Text = _eqService.Apply(
                _settings.EqEnabled,
                _settings.PreampDb,
                bands,
                _lastSnapshot?.RenderName,
                _lastSnapshot?.RenderEndpointId);
        }
        else
        {
            TxtEqApplyMessage.Text = "Settings saved — install Equalizer APO to activate filters.";
        }
    }

    private static string FormatDbShort(double val) =>
        Math.Abs(val) < 0.05 ? "0" : (val > 0 ? $"+{val:0.#}" : $"{val:0.#}");

    // Event handlers
    private void NavTab_Checked(object sender, RoutedEventArgs e)
    {
        if (PanelAudio is null || PanelEq is null || PanelLed is null || PanelDriver is null) return;
        PanelAudio.Visibility = TabAudio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelEq.Visibility = TabEq.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelLed.Visibility = TabLed.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelDriver.Visibility = TabDriver.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

        if (TabEq.IsChecked == true) UpdateEqStatusBanner();
        if (TabLed.IsChecked == true) RefreshHidAndDiagLight();
        if (TabDriver.IsChecked == true) _ = RefreshDiagnosticsAsync();
    }

    private void SliderRenderVol_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents) return;
        _audioService.SetRenderVolume((float)(e.NewValue / 100.0));
        TxtRenderVol.Text = $"{(int)Math.Round(e.NewValue)} %";
    }

    private void BtnMuteRender_Click(object sender, RoutedEventArgs e)
    {
        _audioService.ToggleRenderMute();
        PollAudio();
    }

    private void BtnSetDefaultRender_Click(object sender, RoutedEventArgs e)
    {
        if (_lastSnapshot?.RenderEndpointId is not null)
        {
            _audioService.SetDefaultEndpoint(_lastSnapshot.RenderEndpointId);
            PollAudio(forceDiscovery: true);
        }
    }

    private void SliderCaptureVol_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents) return;
        _audioService.SetCaptureVolume((float)(e.NewValue / 100.0));
        TxtCaptureVol.Text = $"{(int)Math.Round(e.NewValue)} %";
    }

    private void BtnMuteCapture_Click(object sender, RoutedEventArgs e)
    {
        _audioService.ToggleCaptureMute();
        PollAudio();
    }

    private void BtnSetDefaultCapture_Click(object sender, RoutedEventArgs e)
    {
        if (_lastSnapshot?.CaptureEndpointId is not null)
        {
            _audioService.SetDefaultEndpoint(_lastSnapshot.CaptureEndpointId);
            PollAudio(forceDiscovery: true);
        }
    }

    private void ChkMicMonitor_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        if (ChkMicMonitor.IsChecked == true)
        {
            _micMonitor.MonitorGain = (float)(SliderMonitorGain.Value / 100.0);
            if (!_micMonitor.Start(out string? err))
            {
                _suppressUiEvents = true;
                ChkMicMonitor.IsChecked = false;
                _suppressUiEvents = false;
                TxtFooter.Text = err ?? "Failed to start microphone monitor.";
            }
            else
            {
                TxtFooter.Text = "Microphone sidetone enabled (low-latency WinMM).";
            }
        }
        else
        {
            _micMonitor.Stop();
            TxtFooter.Text = "Microphone sidetone disabled.";
        }
    }

    private void SliderMonitorGain_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        _micMonitor.MonitorGain = (float)(e.NewValue / 100.0);
    }

    private void PresetButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: EqPreset preset }) return;
        _suppressUiEvents = true;
        double[] gains = preset.Name == "Custom" ? _settings.CustomEqBands : preset.GainsDb;
        SliderPreamp.Value = preset.PreampDb;
        TxtPreamp.Text = $"{preset.PreampDb:0.0} dB";
        for (int i = 0; i < 10; i++)
        {
            double val = i < gains.Length ? Math.Clamp(gains[i], -12, 12) : 0;
            _eqSliders[i].Value = val;
            _eqValueLabels[i].Text = FormatDbShort(val);
        }
        _settings.ActiveEqPreset = preset.Name;
        HighlightPresetButton(preset.Name);
        _suppressUiEvents = false;
        ApplyEqToApo();
    }

    private void EqSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressUiEvents) return;
        TxtPreamp.Text = $"{SliderPreamp.Value:0.0} dB";
        if (sender is Slider { Tag: int idx })
        {
            _eqValueLabels[idx].Text = FormatDbShort(e.NewValue);
            _settings.CustomEqBands = _eqSliders.Select(s => s.Value).ToArray();
            _settings.ActiveEqPreset = "Custom";
            HighlightPresetButton("Custom");
        }
        ApplyEqToApo();
    }

    private void ChkEqEnabled_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        ApplyEqToApo();
    }

    private void BtnResetEq_Click(object sender, RoutedEventArgs e)
    {
        if (_presetButtons.TryGetValue("Flat", out var flatBtn))
            PresetButton_Click(flatBtn, e);
    }

    private void BtnDownloadEqApo_Click(object sender, RoutedEventArgs e) =>
        OpenUrl("https://sourceforge.net/projects/equalizerapo/");

    private void BtnOpenSpatial_Click(object sender, RoutedEventArgs e) =>
        OpenUrl("ms-settings:sound");

    private void BtnOpenSoundControl_Click(object sender, RoutedEventArgs e) =>
        StartProcess("control.exe", "mmsys.cpl,,0");

    private void BtnOpenMicControl_Click(object sender, RoutedEventArgs e) =>
        StartProcess("control.exe", "mmsys.cpl,,1");

    private void BtnOpenUninstallTool_Click(object sender, RoutedEventArgs e) =>
        OpenUrl("https://www.asus.com/supportonly/armoury%20crate/helpdesk_download/");

    private void BtnRefreshDiag_Click(object sender, RoutedEventArgs e) =>
        _ = RefreshDiagnosticsAsync();

    private void BtnCopyDiag_Click(object sender, RoutedEventArgs e)
    {
        var r = _lastReport;
        if (r is null) return;
        var sb = new StringBuilder();
        sb.AppendLine("=== Strix 300 Control — Diagnostics ===");
        sb.AppendLine($"USB present: {r.HeadsetUsbPresent}");
        sb.AppendLine($"Audio driver (MI_00): {r.AudioDriverName} | {r.AudioDriverProvider} {r.AudioDriverVersion} | MS usbaudio: {r.UsingMicrosoftUsbAudio}");
        sb.AppendLine($"Savitech APO: {r.SavitechApoInfo}");
        sb.AppendLine($"ForteMedia APO: {r.ForteMediaApoInfo}");
        sb.AppendLine($"ROGAUDIOHID: {r.RogAudioHidInfo}");
        sb.AppendLine($"HID (MI_03): Found={_cachedHid.Found}, Mfg={_cachedHid.Manufacturer}, UsagePage=0x{_cachedHid.UsagePage:X4}, In={_cachedHid.InputLength}B, Out={_cachedHid.OutputLength}B");
        sb.AppendLine("Running Armoury services: " + string.Join(", ", r.ArmouryServices.Where(s => s.Status == "Running").Select(s => s.Name)));
        sb.AppendLine("Running Armoury processes: " + string.Join(", ", r.ArmouryProcesses));
        Clipboard.SetText(sb.ToString());
        TxtFooter.Text = "Diagnostics report copied to clipboard.";
    }

    private void Setting_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settings.MinimizeToTrayOnClose = ChkMinToTray.IsChecked == true;
        _settings.GlobalMicHotkeyEnabled = ChkHotkey.IsChecked == true;
        _settingsService.Save(_settings);
        UpdateHotkeyRegistration();
    }

    private void ChkStartup_Changed(object sender, RoutedEventArgs e)
    {
        if (_suppressUiEvents) return;
        _settingsService.SetRunAtStartup(ChkStartup.IsChecked == true);
    }

    private void BtnHideToTray_Click(object sender, RoutedEventArgs e) => Hide();

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_allowExit && _settings.MinimizeToTrayOnClose)
        {
            e.Cancel = true;
            Hide();
        }
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _meterTimer.Stop();
        _hidTimer.Stop();
        _micMonitor.Dispose();
        _audioService.Dispose();

        var hwnd = new WindowInteropHelper(this).Handle;
        if (_hotkeyRegistered && hwnd != IntPtr.Zero)
        {
            UnregisterHotKey(hwnd, HotkeyIdMicMute);
            _hotkeyRegistered = false;
        }

        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayIcon = null;
        }
        _iconActive?.Dispose();
        _iconMuted?.Dispose();
        _iconOffline?.Dispose();
    }

    private static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch { /* ignore */ }
    }

    private static void StartProcess(string file, string args)
    {
        try { Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true }); }
        catch { /* ignore */ }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
