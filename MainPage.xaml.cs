using AndroidBatteryRegulator.Services;
using Microsoft.Win32;

namespace AndroidBatteryRegulator;

public partial class MainPage : ContentPage
{
    private readonly AdbService _adb = new();
    private IDispatcherTimer? _timer;
    private bool _isChargingBlocked;
    private bool _isChecking;
    private const int MaxLogLines = 50;
    private const string StartupKey = "AndroidBatteryRegulator";

    public MainPage()
    {
        InitializeComponent();

        ResumeSlider.ValueChanged += (s, e) =>
        {
            if (e.NewValue >= ThresholdSlider.Value)
                ResumeSlider.Value = ThresholdSlider.Value - 5;
        };
        ThresholdSlider.ValueChanged += (s, e) =>
        {
            if (e.NewValue <= ResumeSlider.Value)
                ThresholdSlider.Value = ResumeSlider.Value + 5;
        };

        AutoStartCheckBox.IsChecked = IsStartupEnabled();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        
        DeviceLabel.Text = "Checking ADB...";
        DeviceLabel.TextColor = Colors.Orange;
        
        var found = await _adb.EnsureAdbInstalledAsync(LogMessage);
        
        if (found)
        {
            AdbPathLabel.Text = $"ADB: {_adb.AdbPath}";
            var connected = await _adb.IsDeviceConnectedAsync();
            DeviceLabel.Text = connected ? "Device: Connected" : "Device: NOT connected";
            DeviceLabel.TextColor = connected ? Colors.LimeGreen : Colors.OrangeRed;
        }
        else
        {
            AdbPathLabel.Text = "ADB not found. Install platform-tools.";
            DeviceLabel.Text = "ADB missing";
            DeviceLabel.TextColor = Colors.OrangeRed;
        }

        await RefreshBatteryAsync();

        if (found && AutoStartCheckBox.IsChecked)
            StartMonitoring();
    }

    private static bool IsStartupEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false);
            return key?.GetValue(StartupKey) != null;
        }
        catch
        {
            return false;
        }
    }

    private static void SetStartupEnabled(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
            if (enable)
            {
                var path = Environment.ProcessPath;
                if (path != null)
                    key?.SetValue(StartupKey, path);
            }
            else
            {
                key?.DeleteValue(StartupKey, false);
            }
        }
        catch { }
    }

    private void OnAutoStartChanged(object? sender, CheckedChangedEventArgs e)
    {
        SetStartupEnabled(e.Value);
        LogMessage(e.Value ? "Startup registration added" : "Startup registration removed");
    }

    private async Task RefreshBatteryAsync()
    {
        var level = await _adb.GetBatteryLevelAsync();
        var status = await _adb.GetBatteryStatusAsync();

        if (level.HasValue)
            BatteryLabel.Text = $"{level.Value} %";

        if (status.HasValue)
        {
            StatusLabel.Text = status.Value switch
            {
                2 => "Status: Charging",
                3 => "Status: Discharging",
                4 => "Status: Not charging",
                5 => "Status: Full",
                _ => "Status: Unknown"
            };
        }
    }

    private void OnThresholdChanged(object? sender, ValueChangedEventArgs e)
    {
        ThresholdValueLabel.Text = $"Stop at: {e.NewValue:F0}%";
        if (e.NewValue <= ResumeSlider.Value)
            ResumeSlider.Value = Math.Max(ResumeSlider.Minimum, e.NewValue - 5);
    }

    private void OnResumeChanged(object? sender, ValueChangedEventArgs e)
    {
        ResumeValueLabel.Text = $"Resume at: {e.NewValue:F0}%";
        if (e.NewValue >= ThresholdSlider.Value)
            ThresholdSlider.Value = Math.Min(ThresholdSlider.Maximum, e.NewValue + 5);
    }

    private async void OnRefreshClicked(object? sender, EventArgs e)
    {
        await RefreshBatteryAsync();
    }

    private async void OnResetBatteryClicked(object? sender, EventArgs e)
    {
        var connected = await _adb.IsDeviceConnectedAsync();
        if (!connected)
        {
            LogMessage("Error: Device is not connected.");
            return;
        }

        var ok = await _adb.ResumeChargingAsync();
        if (ok)
        {
            _isChargingBlocked = false;
            LogMessage("Battery charging state reverted to normal (reset).");
            await RefreshBatteryAsync();
        }
        else
        {
            LogMessage("Failed to reset battery charging state.");
        }
    }

    private void OnToggleClicked(object? sender, EventArgs e)
    {
        if (_timer is { IsRunning: true })
        {
            StopMonitoring();
        }
        else
        {
            StartMonitoring();
        }
    }

    private void StartMonitoring()
    {
        if (!int.TryParse(IntervalEntry.Text, out var interval) || interval < 5)
            interval = 15;

        _isChargingBlocked = false;
        _isChecking = false;

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(interval);
        _timer.Tick += OnTimerTick;
        _timer.Start();

        ToggleButton.Text = "Stop";
        ToggleButton.BackgroundColor = Color.FromArgb("#D0503B");
        LogMessage($"Monitoring started (interval={interval}s, stop≥{(int)ThresholdSlider.Value}%, resume≤{(int)ResumeSlider.Value}%)");

        _ = TickAsync();
    }

    private void StopMonitoring()
    {
        if (_timer != null)
        {
            _timer.Stop();
            _timer.Tick -= OnTimerTick;
            _timer = null;
        }

        _ = _adb.ResumeChargingAsync();
        _isChargingBlocked = false;

        ToggleButton.Text = "Start";
        ToggleButton.BackgroundColor = Color.FromArgb("#96C339");
        LogMessage("Monitoring stopped, battery state reset");
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        _ = TickAsync();
    }

    private async Task TickAsync()
    {
        if (_isChecking) return;
        _isChecking = true;
        try
        {
            var level = await _adb.GetBatteryLevelAsync();
            var status = await _adb.GetBatteryStatusAsync();

            Dispatcher.Dispatch(() =>
            {
                if (level.HasValue)
                    BatteryLabel.Text = $"{level.Value} %";
                if (status.HasValue)
                {
                    StatusLabel.Text = status.Value switch
                    {
                        2 => "Status: Charging",
                        3 => "Status: Discharging",
                        4 => "Status: Not charging",
                        5 => "Status: Full",
                        _ => "Status: Unknown"
                    };
                }
            });

            var connected = await _adb.IsDeviceConnectedAsync();
            Dispatcher.Dispatch(() =>
            {
                DeviceLabel.Text = connected ? "Device: Connected" : "Device: NOT connected";
                DeviceLabel.TextColor = connected ? Colors.LimeGreen : Colors.OrangeRed;
            });

            if (!connected)
                return;

            if (!level.HasValue || !status.HasValue)
                return;

            var threshold = (int)ThresholdSlider.Value;
            var resume = (int)ResumeSlider.Value;

            if (level.Value >= threshold && status.Value == 2 && !_isChargingBlocked)
            {
                var ok = await _adb.StopChargingAsync();
                if (ok)
                {
                    _isChargingBlocked = true;
                    LogMessage($"STOP charging: battery {level.Value}% ≥ {threshold}%");
                }
            }
            else if (level.Value <= resume && _isChargingBlocked)
            {
                if (status.Value == 4 || status.Value == 1)
                {
                    var ok = await _adb.ResumeChargingAsync();
                    if (ok)
                    {
                        _isChargingBlocked = false;
                        LogMessage($"RESUME charging: battery {level.Value}% ≤ {resume}%");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            LogMessage($"Error: {ex.Message}");
        }
        finally
        {
            _isChecking = false;
        }
    }

    private void LogMessage(string message)
    {
        Dispatcher.Dispatch(() =>
        {
            var lines = LogLabel.Text?.Split('\n', StringSplitOptions.RemoveEmptyEntries) ?? [];
            var newLines = new[] { $"{DateTime.Now:HH:mm:ss}  {message}" };
            var combined = newLines.Concat(lines).Take(MaxLogLines);
            LogLabel.Text = string.Join("\n", combined);
        });
    }

    private async void OnGithubTapped(object? sender, EventArgs e)
    {
        try
        {
            await Launcher.Default.OpenAsync("https://github.com/VANTASEED");
        }
        catch { }
    }
}
