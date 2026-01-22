// using DataGateTunManager.Enums;
//
// namespace DataGateTunManager;
//
// public sealed class TapManager
// {
//     private readonly IProcessShell _shell;
//     private readonly AppEnvironment _env;
//
//     public TapManager(IProcessShell shell, AppEnvironment env)
//     {
//         _shell = shell;
//         _env = env;
//     }
//
//     public async Task<ExitCode> InstallAsync(CancellationToken ct)
//     {
//         if (!File.Exists(_env.TapInfPath))
//         {
//             _shell.Logger.Error($"INF not found: {_env.TapInfPath}");
//             return ExitCode.ToolNotFound;
//         }
//
//         if (!File.Exists(_env.DevconPath))
//         {
//             _shell.Logger.Error($"devcon.exe not found: {_env.DevconPath}");
//             return ExitCode.ToolNotFound;
//         }
//
//         var rc = await _shell.RunAsync("pnputil", $"/add-driver \"{_env.TapInfPath}\" /install", ct);
//         if (rc != 0) return ExitCode.OperationFailed;
//
//         rc = await _shell.RunAsync(_env.DevconPath, $"install \"{_env.TapInfPath}\" {_env.TargetHardwareId}", ct);
//         if (rc != 0) return ExitCode.OperationFailed;
//
//         await RenameFirstTapAdapterBestEffortAsync(ct);
//         return ExitCode.Ok;
//     }
//
//     public async Task<ExitCode> UninstallAsync(CancellationToken ct)
//     {
//         if (!File.Exists(_env.DevconPath))
//         {
//             _shell.Logger.Error($"devcon.exe not found: {_env.DevconPath}");
//             return ExitCode.ToolNotFound;
//         }
//
//         var rc = await _shell.RunAsync(_env.DevconPath, $"remove {_env.TargetHardwareId}", ct);
//         return rc == 0 ? ExitCode.Ok : ExitCode.OperationFailed;
//     }
//
//     public async Task<ExitCode> StatusAsync(CancellationToken ct)
//     {
//         var rc = await _shell.RunAsync(
//             "powershell",
//             "-NoProfile -ExecutionPolicy Bypass -Command " +
//             "\"Get-NetAdapter | Select Name, Status, InterfaceDescription | Format-Table -AutoSize\"",
//             ct);
//
//         return rc == 0 ? ExitCode.Ok : ExitCode.OperationFailed;
//     }
//
//     private async Task RenameFirstTapAdapterBestEffortAsync(CancellationToken ct)
//     {
//         await _shell.RunAsync(
//             "powershell",
//             "-NoProfile -ExecutionPolicy Bypass -Command " +
//             $"\"$a=Get-NetAdapter | ? {{$_.InterfaceDescription -like '*TAP-Windows*'}} | Select -First 1; " +
//             $"if($a){{Rename-NetAdapter -Name $a.Name -NewName '{_env.TargetAdapterName}' -ErrorAction SilentlyContinue}}\"",
//             ct);
//     }
// }