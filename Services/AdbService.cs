using System.Diagnostics;
using System.Text.RegularExpressions;
using System.IO.Compression;

namespace AndroidBatteryRegulator.Services;

public class AdbService
{
    private string? _adbPath;

    public string? AdbPath => _adbPath;

    public bool FindAdb()
    {
        if (!string.IsNullOrEmpty(_adbPath))
            return true;

        var candidates = new List<string>
        {
            "adb",
            "adb.exe",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Android", "Sdk", "platform-tools", "adb.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                "Android", "android-sdk", "platform-tools", "adb.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "Android", "android-sdk", "platform-tools", "adb.exe"),
            Path.Combine(FileSystem.AppDataDirectory, "platform-tools", "adb.exe"),
            @"C:\Android\platform-tools\adb.exe",
        };

        if (Environment.GetEnvironmentVariable("ANDROID_HOME") is { } home)
        {
            candidates.Insert(0, Path.Combine(home, "platform-tools", "adb.exe"));
        }

        foreach (var candidate in candidates)
        {
            try
            {
                using var proc = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = candidate,
                        Arguments = "version",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                    }
                };
                proc.Start();
                proc.WaitForExit(3000);
                if (proc.ExitCode == 0)
                {
                    _adbPath = candidate;
                    return true;
                }
            }
            catch
            {
            }
        }

        _adbPath = null;
        return false;
    }

    public async Task<bool> EnsureAdbInstalledAsync(Action<string> logCallback)
    {
        if (FindAdb())
        {
            return true;
        }

        var customFolder = Path.Combine(FileSystem.AppDataDirectory, "platform-tools");
        var customAdbPath = Path.Combine(customFolder, "adb.exe");
        if (File.Exists(customAdbPath))
        {
            _adbPath = customAdbPath;
            return true;
        }

        try
        {
            logCallback("ADB not found. Downloading platform-tools from Google...");
            
            var zipPath = Path.Combine(FileSystem.AppDataDirectory, "platform-tools.zip");
            
            using (var client = new HttpClient())
            {
                var response = await client.GetAsync("https://dl.google.com/android/repository/platform-tools-latest-windows.zip");
                response.EnsureSuccessStatusCode();
                
                using (var fs = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    await response.Content.CopyToAsync(fs);
                }
            }

            logCallback("Download complete. Extracting platform-tools...");
            
            if (Directory.Exists(customFolder))
            {
                Directory.Delete(customFolder, true);
            }
            
            ZipFile.ExtractToDirectory(zipPath, FileSystem.AppDataDirectory);
            
            try
            {
                File.Delete(zipPath);
            }
            catch {}

            if (File.Exists(customAdbPath))
            {
                _adbPath = customAdbPath;
                logCallback("ADB installed successfully!");
                return true;
            }
            else
            {
                logCallback("Error: adb.exe not found after extraction.");
                return false;
            }
        }
        catch (Exception ex)
        {
            logCallback($"Failed to download ADB: {ex.Message}");
            return false;
        }
    }

    public async Task<string> RunAdbCommandAsync(string arguments)
    {
        if (_adbPath == null)
            throw new InvalidOperationException("ADB not found. Please install Android SDK platform-tools.");

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = _adbPath,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
            }
        };

        process.Start();
        var output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();
        return output;
    }

    public async Task<bool> IsDeviceConnectedAsync()
    {
        try
        {
            var output = await RunAdbCommandAsync("devices");
            var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                if (line.Trim().EndsWith("\tdevice") || line.Trim().EndsWith(" device"))
                    return true;
            }
            return false;
        }
        catch
        {
            return false;
        }
    }

    public async Task<int?> GetBatteryLevelAsync()
    {
        try
        {
            var output = await RunAdbCommandAsync("shell dumpsys battery");
            var match = Regex.Match(output, @"\s+level:\s+(\d+)");
            if (match.Success && int.TryParse(match.Groups[1].Value, out var level))
                return level;
            return null;
        }
        catch
        {
            return null;
        }
    }

    public async Task<int?> GetBatteryStatusAsync()
    {
        try
        {
            var output = await RunAdbCommandAsync("shell dumpsys battery");
            var match = Regex.Match(output, @"\s+status:\s+(\d+)");
            if (match.Success && int.TryParse(match.Groups[1].Value, out var status))
                return status;
            return null;
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> StopChargingAsync()
    {
        try
        {
            await RunAdbCommandAsync("shell dumpsys battery set status 1");
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> ResumeChargingAsync()
    {
        try
        {
            await RunAdbCommandAsync("shell dumpsys battery reset");
            return true;
        }
        catch
        {
            return false;
        }
    }
}
