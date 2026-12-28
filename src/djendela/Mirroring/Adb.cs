using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Djendela.Engine;

namespace Djendela.Mirroring;

/// <param name="State">"device" kalau siap, "unauthorized" kalau belum diizinkan di HP.</param>
internal sealed record AdbDevice(string Serial, string State, string? Model)
{
    public bool IsReady => State == "device";
    public bool IsWifi => Serial.Contains(':');
}

/// <summary>
/// adb milik djendela sendiri. Server-nya memakai port khusus, jadi tidak mengganggu dan
/// tidak ikut mematikan adb milik aplikasi lain seperti Android Studio.
/// </summary>
internal sealed partial class Adb(string exePath, JobObject job) : IDisposable
{
    private const string Port = "15037";
    private EngineProcess? _server;

    public void StartServer()
    {
        var info = new ProcessStartInfo(exePath) { WorkingDirectory = AppPaths.Data };
        info.ArgumentList.Add("nodaemon");
        info.ArgumentList.Add("server");
        Configure(info);
        _server = new EngineProcess(info, job, stopWithCtrlC: false);
        _server.Start();
    }

    /// <summary>Dipakai juga oleh scrcpy, supaya memakai server adb yang sama.</summary>
    public void Configure(ProcessStartInfo info)
    {
        info.Environment["ADB"] = exePath;
        info.Environment["ANDROID_ADB_SERVER_PORT"] = Port;
        // Pencarian HP otomatis di jaringan tidak dipakai, jadi port-nya tidak usah dibuka.
        info.Environment["ADB_MDNS"] = "0";
        info.Environment.Remove("ANDROID_SERIAL");
        info.Environment.Remove("ADB_SERVER_SOCKET");
    }

    public async Task<List<AdbDevice>> GetDevicesAsync(CancellationToken cancel) =>
        ParseDevices(await RunAsync(cancel, "devices", "-l"));

    /// <summary>Alamat Wi-Fi HP, atau null kalau Wi-Fi-nya mati.</summary>
    public async Task<string?> GetWifiAddressAsync(string serial, CancellationToken cancel)
    {
        var match = WifiRoute().Match(await RunAsync(cancel, "-s", serial, "shell", "ip", "route"));
        return match.Success ? match.Groups[1].Value : null;
    }

    public async Task<bool> ConnectAsync(string address, CancellationToken cancel)
    {
        // adb tetap keluar dengan kode 0 walau gagal, jadi yang dilihat teksnya.
        var output = await RunAsync(cancel, "connect", address);
        return output.Contains("connected to ") && !output.Contains("cannot") && !output.Contains("failed");
    }

    public async Task<string> RunAsync(CancellationToken cancel, params string[] args)
    {
        cancel.ThrowIfCancellationRequested();
        var info = new ProcessStartInfo(exePath)
        {
            WorkingDirectory = AppPaths.Data,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        Configure(info);

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromSeconds(8));
        using var process = Process.Start(info)!;
        try
        {
            job.Add(process);
        }
        catch (System.ComponentModel.Win32Exception) when (process.HasExited) { }
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(limit.Token);
            var error = process.StandardError.ReadToEndAsync(limit.Token);
            await process.WaitForExitAsync(limit.Token);
            return await output + await error;
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill();
            cancel.ThrowIfCancellationRequested();
            Log.Write("adb", $"\"{args[0]}\" kelamaan, dihentikan");
            return "";
        }
    }

    public void Dispose() => _server?.Dispose();

    private static List<AdbDevice> ParseDevices(string output)
    {
        var devices = new List<AdbDevice>();
        foreach (Match match in DeviceLine().Matches(output))
        {
            var model = Model().Match(match.Groups[3].Value);
            devices.Add(new(match.Groups[1].Value, match.Groups[2].Value,
                model.Success ? model.Groups[1].Value.Replace('_', ' ') : null));
        }
        return devices;
    }

    // Contoh: R5CT1234   device product:x model:SM_A546E device:a54x transport_id:1
    [GeneratedRegex(@"^(\S+)[ \t]+(device|unauthorized|offline|authorizing|connecting|recovery|sideload|bootloader|no permissions)\b(.*)$", RegexOptions.Multiline)]
    private static partial Regex DeviceLine();

    [GeneratedRegex(@"model:(\S+)")]
    private static partial Regex Model();

    // Contoh: 192.168.1.0/24 dev wlan0 proto kernel scope link src 192.168.1.7
    [GeneratedRegex(@"dev wlan\S* .*src (\d+\.\d+\.\d+\.\d+)")]
    private static partial Regex WifiRoute();
}
