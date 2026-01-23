using DataGateTunManager.Enums;

namespace DataGateTunManager;

public sealed class TunManager
{
    private readonly IProcessShell _shell;
    private readonly AppEnvironment _env;
    private readonly WintunApi _wintun;
    private readonly ILogger _logger;

    public TunManager(IProcessShell shell, AppEnvironment env, WintunApi wintun, ILogger logger)
    {
        _shell = shell;
        _env = env;
        _wintun = wintun;
        _logger = logger;
    }

    public async Task<ExitCode> InstallAsync(CancellationToken ct)
    {
        if (!_wintun.IsAvailable())
        {
            _logger.Error($"wintun.dll not found: {_env.WintunDllPath}");
            return ExitCode.DependencyMissing;
        }

        var rc = _wintun.TryLoad();
        if (rc != ExitCode.Ok)
            return rc;

        try
        {
            var existing = _wintun.OpenAdapter(_env.AdapterName, out var openErr);
            if (existing != nint.Zero)
            {
                _wintun.CloseAdapter(existing);
                _logger.Info($"Adapter already exists: {_env.AdapterName}");
                return ExitCode.Ok;
            }

            _logger.Info($"WintunOpenAdapter failed. Win32Error={openErr}");

            _logger.Info($"Creating adapter. Name='{_env.AdapterName}', Type='{_env.TunnelType}'");

            var adapter = _wintun.CreateAdapter(_env.AdapterName, _env.TunnelType, requestedGuid: null,
                out var createErr);

            _logger.Info($"WintunCreateAdapter returned: 0x{adapter.ToInt64():X}");

            if (adapter == nint.Zero)
            {
                _logger.Error($"WintunCreateAdapter failed. Win32Error={createErr}");
                await DumpDiagnostics(ct);
                return ExitCode.OperationFailed;
            }

            _wintun.CloseAdapter(adapter);

            // Verify by PnP (more reliable than NetAdapter immediately after creation)
            var ps =
                "-NoProfile -ExecutionPolicy Bypass -Command " +
                $"\"Get-PnpDevice -Class Net | ? {{$_.FriendlyName -eq '{EscapePs(_env.AdapterName)}'}} | " +
                "Select Status,FriendlyName,InstanceId | Format-Table -AutoSize\"";

            var pnp = await _shell.RunAsync("powershell", ps, ct);
            _logger.Info($"PnP verify exitcode: {pnp.ExitCode}");

            if (string.IsNullOrWhiteSpace(pnp.StdOut) || pnp.StdOut.Contains("----"))
            {
                _logger.Error("Adapter handle was returned, but PnP device was NOT found.");
                await DumpDiagnostics(ct);
                return ExitCode.OperationFailed;
            }

            _logger.Info($"Adapter created and verified: {_env.AdapterName}");
            return ExitCode.Ok;
        }
        catch (Exception ex)
        {
            _logger.Error($"Install failed: {ex}");
            await DumpDiagnostics(ct);
            return ExitCode.OperationFailed;
        }
        finally
        {
            _wintun.Unload();
        }
    }

    public async Task<ExitCode> UninstallAsync(CancellationToken ct)
    {
        _logger.Info($"Trying to remove adapter '{_env.AdapterName}'");

        // Again: explicit outputs, so we know WHICH branch ran and WHY.
        var ps =
            "-NoProfile -ExecutionPolicy Bypass -Command " +
            $"\"$name='{EscapePsSingleQuoted(_env.AdapterName)}';" +

            // 1) Try remove by NetAdapter name
            "$a=Get-NetAdapter -Name $name -ErrorAction SilentlyContinue;" +
            "if($a){" +
            "  'FOUND_NETADAPTER';" +
            "  $a | Select Name,Status,InterfaceDescription | Format-List | Out-String;" +
            "  Remove-NetAdapter -Name $a.Name -Confirm:$false -ErrorAction Stop;" +
            "  'REMOVED_NETADAPTER'; exit 0" +
            "}" +

            // 2) Try remove by PnP device
            "$p=Get-PnpDevice -Class Net -ErrorAction SilentlyContinue | ? { $_.FriendlyName -eq $name } | Select -First 1;" +
            "if($p){" +
            "  'FOUND_PNP';" +
            "  $p | Select Status,FriendlyName,InstanceId | Format-List | Out-String;" +
            "  Remove-PnpDevice -InstanceId $p.InstanceId -Confirm:$false -ErrorAction Stop;" +
            "  'REMOVED_PNP'; exit 0" +
            "}" +

            "'NOTFOUND'; exit 10\"";

        var run = await _shell.RunAsync("powershell", ps, ct);

        _logger.Info($"Uninstall powershell exitcode: {run.ExitCode}");
        if (!string.IsNullOrWhiteSpace(run.StdOut))
            _logger.Info(run.StdOut.TrimEnd());
        if (!string.IsNullOrWhiteSpace(run.StdErr))
            _logger.Error(run.StdErr.TrimEnd());

        var result = run.ExitCode switch
        {
            0 => ExitCode.Ok,
            10 => ExitCode.NotFound,
            _ => ExitCode.OperationFailed
        };

        _logger.Info($"Uninstall result: {result}");
        return result;
    }

    public async Task<ExitCode> StatusAsync(CancellationToken ct)
    {
        var rc = await _shell.RunAsync(
            "powershell",
            "-NoProfile -ExecutionPolicy Bypass -Command " +
            "\"Get-NetAdapter | Select Name, Status, InterfaceDescription | Format-Table -AutoSize\"",
            ct);

        return rc.ExitCode == 0 ? ExitCode.Ok : ExitCode.OperationFailed;
    }

    private async Task DumpDiagnostics(CancellationToken ct)
    {
        _logger.Info($"ExeDir: {_env.BaseDir}");
        _logger.Info($"AdapterName: {_env.AdapterName}");
        _logger.Info($"TunnelType: {_env.TunnelType}");
        _logger.Info($"WintunDll: {_env.WintunDllPath}");

        await _shell.RunAsync(
            "powershell",
            "-NoProfile -ExecutionPolicy Bypass -Command " +
            "\"Get-PnpDevice -Class Net | Select Status,FriendlyName,InstanceId | Format-Table -AutoSize\"",
            ct);

        await _shell.RunAsync(
            "powershell",
            "-NoProfile -ExecutionPolicy Bypass -Command " +
            "\"Get-NetAdapter | Select Name,Status,InterfaceDescription,ifIndex | Sort-Object ifIndex | Format-Table -AutoSize\"",
            ct);
    }

    private static string EscapePs(string s) => s.Replace("'", "''");
    private static string EscapePsSingleQuoted(string s) => s.Replace("'", "''");
}
