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

    public Task<ExitCode> InstallAsync(CancellationToken ct)
    {
        if (!_wintun.IsAvailable())
        {
            _logger.Error($"wintun.dll not found: {_env.WintunDllPath}");
            return Task.FromResult(ExitCode.DependencyMissing);
        }

        var rc = _wintun.TryLoad();
        if (rc != ExitCode.Ok)
            return Task.FromResult(rc);

        try
        {
            var existing = _wintun.OpenAdapter(_env.AdapterName);
            if (existing != nint.Zero)
            {
                _wintun.CloseAdapter(existing);
                _logger.Info($"Adapter already exists: {_env.AdapterName}");
                return Task.FromResult(ExitCode.Ok);
            }

            var adapter = _wintun.CreateAdapter(_env.AdapterName, _env.TunnelType, requestedGuid: null);
            if (adapter == nint.Zero)
            {
                _logger.Error("WintunCreateAdapter returned NULL.");
                return Task.FromResult(ExitCode.OperationFailed);
            }

            _wintun.CloseAdapter(adapter);
            _logger.Info($"Adapter created: {_env.AdapterName}");
            return Task.FromResult(ExitCode.Ok);
        }
        catch (Exception ex)
        {
            _logger.Error($"Install failed: {ex.Message}");
            return Task.FromResult(ExitCode.OperationFailed);
        }
        finally
        {
            _wintun.Unload();
        }
    }

    public async Task<ExitCode> UninstallAsync(CancellationToken ct)
    {
        _logger.Info($"Trying to remove adapter '{_env.AdapterName}'");

        var ps =
            "-NoProfile -ExecutionPolicy Bypass -Command " +
            $"\"$name='{EscapePsSingleQuoted(_env.AdapterName)}';" +
            "$a=Get-NetAdapter -Name $name -ErrorAction SilentlyContinue;" +
            "if($a){Remove-NetAdapter -Name $a.Name -Confirm:$false -ErrorAction Stop; exit 0 }" +
            "$p=Get-PnpDevice -Class Net -ErrorAction SilentlyContinue | ? { $_.FriendlyName -eq $name } | Select -First 1;" +
            "if($p){Remove-PnpDevice -InstanceId $p.InstanceId -Confirm:$false -ErrorAction Stop; exit 0 }" +
            "exit 10\"";

        var rc = await _shell.RunAsync("powershell", ps, ct);

        var result = rc switch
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

        return rc == 0 ? ExitCode.Ok : ExitCode.OperationFailed;
    }

    private static string EscapePsSingleQuoted(string s) => s.Replace("'", "''");
}
