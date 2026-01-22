using System.Globalization;
using DataGateTunManager.Enums;
using DataGateTunManager.Models;

namespace DataGateTunManager;

public static class Cli
{
    public static async Task<ExitCode> RunAsync(string[] args, CancellationToken ct)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: tunmgr install|uninstall|status");
            return ExitCode.InvalidArgs;
        }

        var env = AppEnvironment.FromAppBaseDirectory();
        var shell = new ProcessShell(new ConsoleLogger());

        if (!AdminGuard.IsAdministrator())
        {
            shell.Logger.Error("Administrator privileges are required.");
            return ExitCode.NotAdministrator;
        }

        var cmd = args[0].Trim().ToLower(CultureInfo.InvariantCulture);

        var tap = new TapManager(shell, env);

        return cmd switch
        {
            "install" => await tap.InstallAsync(ct),
            "uninstall" => await tap.UninstallAsync(ct),
            "status" => await tap.StatusAsync(ct),
            _ => ExitCode.InvalidArgs
        };
    }
}