using GestureSign.Foundation.Intent;
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GestureSign.WinUI.Services;

internal sealed class IntentComponentService
{
    private static readonly HttpClient Client = new() { Timeout = Timeout.InfiniteTimeSpan };
    private readonly Func<Process?> _findRunningDaemon;
    private readonly HttpClient _client;
    private readonly IntentComponentAsset? _asset;
    public IntentComponentService(Func<Process?> findRunningDaemon, HttpClient? client = null, IntentComponentAsset? asset = null)
    {
        _findRunningDaemon = findRunningDaemon;
        _client = client ?? Client;
        _asset = asset;
    }
    private readonly SemaphoreSlim _requests = new(1, 1);
    private Process? _host;
    public static string InstallDirectory => IntentComponentLocation.Resolve(AppContext.BaseDirectory);
    public static string Executable => IntentComponentPackage.RuntimeExecutable(InstallDirectory);
    public string Backend { get; set; } = "Cpu";
    private static IntentComponentManifest? ReadInstalledManifest()
    {
        try
        {
            var manifest = IntentFiles.Read<IntentComponentManifest>(Path.Combine(InstallDirectory, "component.json"));
            return File.Exists(Executable) && IntentComponentPackage.IsCompatible(manifest, Architecture) ? manifest : null;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (JsonException) { return null; }
    }
    public bool HardwareInstalled => ReadInstalledManifest()?.Backend == "Hardware";
    public bool Installed => ReadInstalledManifest() is not null;
    public static string Architecture => RuntimeInformation.OSArchitecture == System.Runtime.InteropServices.Architecture.Arm64 ? "arm64" : "x64";
    private static IntentComponentAsset[] ReadCatalog() =>
        IntentFiles.Read<IntentComponentAsset[]>(Path.Combine(AppContext.BaseDirectory, "Assets", "intent-dlc.catalog.json")) ?? [];

    private bool MatchesSelection(IntentComponentAsset asset) =>
        asset.Architecture == Architecture && asset.Backend == Backend && asset.Version == IntentComponentPackage.ComponentVersion;

    public IntentComponentAsset Asset => BundledAsset(Backend);

    private IntentComponentAsset BundledAsset(string backend) => _asset ?? ReadCatalog().FirstOrDefault(asset =>
        asset.Architecture == Architecture && asset.Backend == backend && asset.Version == IntentComponentPackage.ComponentVersion)
        ?? throw new InvalidDataException("此版本尚未提供匹配的组件下载目录。");

    public async Task<bool> DownloadAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(10));
        var installed = _asset is null ? ReadInstalledManifest() : null;
        var backend = installed?.Backend ?? Backend;
        var latest = _asset is null ? await ComponentReleaseCatalog.FindAsync(_client, "intent-dlc-v",
            Version.Parse(IntentComponentPackage.ComponentVersion),
            version => $"GestureSign-IntentDlc-{version}-{backend.ToLowerInvariant()}-win-{Architecture}.zip",
            requireDigest: true, timeout.Token) : null;
        var asset = latest is null ? BundledAsset(backend) : new IntentComponentAsset(Architecture, latest.Version.ToString(),
            Path.GetFileName(latest.Package.AbsolutePath), latest.Bytes, latest.Sha256!, latest.Package.AbsoluteUri, backend);
        if (installed is not null && installed.Backend == asset.Backend &&
            Version.TryParse(installed.Version, out var installedVersion) && installedVersion >= Version.Parse(asset.Version))
            return false;
        if (asset.Bytes is <= 0 or > 512L * 1024 * 1024) throw new InvalidDataException("组件下载大小异常。");
        IntentComponentLocation.CheckWritable(InstallDirectory);
        if (!Uri.TryCreate(asset.Url, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.Host != "github.com" || !uri.AbsolutePath.StartsWith("/Tomclanc/GestureSignv2/releases/download/", StringComparison.Ordinal)) throw new InvalidDataException("组件下载地址无效。");
        var temp = Path.Combine(Path.GetTempPath(), "IntentDlc-" + Guid.NewGuid().ToString("N") + ".zip");
        try
        {
            using var response = await _client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (response.StatusCode == HttpStatusCode.NotFound) throw new IOException("这个组件版本尚未上传到 GitHub Releases，可先选择“导入组件包”使用配套离线包。");
            response.EnsureSuccessStatusCode();
            await using (var input = await response.Content.ReadAsStreamAsync(timeout.Token))
            await using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, true))
            {
                var buffer = new byte[131072]; long received = 0;
                while (true)
                {
                    int count = await input.ReadAsync(buffer, timeout.Token); if (count == 0) break;
                    received += count; if (received > asset.Bytes) throw new InvalidDataException("组件下载大小异常。");
                    await output.WriteAsync(buffer.AsMemory(0, count), timeout.Token); progress.Report(received * 90d / asset.Bytes);
                }
            }
            await InstallVerifiedAsync(temp, asset, cancellationToken);
            progress.Report(100);
            return true;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
    public async Task InstallAsync(string archivePath, CancellationToken cancellationToken)
    {
        IntentComponentLocation.CheckWritable(InstallDirectory);
        var filename = Path.GetFileName(archivePath);
        var asset = _asset ?? ReadCatalog().FirstOrDefault(candidate =>
            MatchesSelection(candidate) && string.Equals(candidate.FileName, filename, StringComparison.OrdinalIgnoreCase)) ?? Asset;
        await InstallVerifiedAsync(archivePath, asset, cancellationToken);
    }

    private Task InstallVerifiedAsync(string archivePath, IntentComponentAsset asset, CancellationToken token)
    {
        var destination = InstallDirectory;
        return Task.Run(() => IntentComponentPackage.Install(archivePath, asset, destination, token,
            () => StopAsync().GetAwaiter().GetResult()), token);
    }

    public async Task UninstallAsync()
    {
        await StopAsync();
        // Only the fixed component payload is removed; local samples/model live elsewhere.
        await Task.Run(() => { if (Directory.Exists(InstallDirectory)) Directory.Delete(InstallDirectory, true); });
    }
    public async Task<IntentHostResponse> SendAsync(IntentHostRequest request, bool start = true)
    {
        await _requests.WaitAsync();
        try
        {
            try { return await ExchangeAsync(request, 1000); }
            catch (HostUnavailableException) when (start)
            {
                if (!Installed) throw new InvalidOperationException("请先下载或导入学习组件。");
                void StartHost()
                {
                    using var daemon = _findRunningDaemon()
                        ?? throw new InvalidOperationException("请先启动 GestureSign 手势后台。");
                    var info = new ProcessStartInfo(Executable) { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden, WorkingDirectory = Path.GetDirectoryName(Executable)! };
                    info.Environment["DOTNET_DISABLE_GUI_ERRORS"] = "1";
                    info.ArgumentList.Add("--serve"); info.ArgumentList.Add("--daemon-pid"); info.ArgumentList.Add(daemon.Id.ToString());
                    if (Environment.ProcessPath is { } host)
                    {
                        info.ArgumentList.Add("--host");
                        info.ArgumentList.Add(host);
                    }
                    _host?.Dispose(); _host = Process.Start(info);
                }
                // An earlier UI or daemon can own the engine during cold initialization.
                try { return await IntentHostReadiness.WaitAsync(() => ExchangeAsync(request, 1000),
                    ex => ex is HostUnavailableException, HostRunning, StartHost, TimeSpan.FromSeconds(30)); }
                catch (HostUnavailableException) when (_host?.HasExited == true)
                {
                    throw new HostUnavailableException(new IOException($"Learning engine exited ({_host.ExitCode}). Executable={Executable}; Architecture={Architecture}"));
                }
            }
        }
        finally { _requests.Release(); }
    }
    private static bool HostRunning()
    {
        try
        {
            Directory.CreateDirectory(IntentFiles.Root);
            using var file = new FileStream(Path.Combine(IntentFiles.Root, "host.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            return false;
        }
        catch (IOException) { return true; }
    }
    internal static bool IsConnectionFailure(Exception ex) => ex is HostUnavailableException or OperationCanceledException;
    private static async Task<IntentHostResponse> ExchangeAsync(IntentHostRequest request, int milliseconds)
    {
        using var timeout = new CancellationTokenSource(milliseconds);
        using var pipe = new NamedPipeClientStream(".", IntentFiles.PipeName + ".control", PipeDirection.InOut, PipeOptions.Asynchronous);
        try { await pipe.ConnectAsync(timeout.Token); }
        catch (Exception ex) when (ex is IOException or OperationCanceledException) { throw new HostUnavailableException(ex); }
        // Connecting and reading a full sample summary have separate budgets.
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        using var reader = new StreamReader(pipe, leaveOpen: true); using var writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
        await writer.WriteLineAsync(JsonSerializer.Serialize(request).AsMemory(), timeout.Token);
        var line = await reader.ReadLineAsync(timeout.Token);
        if (line == null || line.Length > 1_000_000) throw new InvalidDataException("学习组件响应无效。");
        var response = JsonSerializer.Deserialize<IntentHostResponse>(line) ?? throw new InvalidDataException("学习组件未返回状态。");
        if (response.Protocol != 2) throw new InvalidDataException("请更新学习组件。");
        if (response.Error != null) throw new InvalidOperationException(response.Error);
        return response;
    }
    private sealed class HostUnavailableException(Exception inner) : IOException("学习引擎未连接。", inner)
    {
        public override string ToString() => base.ToString() + $"\nIntent pipe={IntentFiles.PipeName}.control; DataRoot={IntentFiles.Root}";
    }
    private async Task StopAsync()
    {
        // Older engines clear preferences on stop. Preserve the user's choices
        // across component replacement without changing samples or the model.
        var preferencesPath = Path.Combine(IntentFiles.Root, "preferences.json");
        var preferences = File.Exists(preferencesPath) ? File.ReadAllBytes(preferencesPath) : null;
        try
        {
            try { await SendAsync(new("stop"), start: false); }
            catch (IOException) { }
            catch (OperationCanceledException) { }
            for (int i = 0; i < 30; i++)
            {
                if (!HostRunning()) return;
                await Task.Delay(100);
            }
            throw new IOException("学习组件正在退出，请稍后重试。");
        }
        finally
        {
            if (preferences is not null) File.WriteAllBytes(preferencesPath, preferences);
        }
    }
}
