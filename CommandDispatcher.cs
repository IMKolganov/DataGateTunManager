using System.Security.Principal;
using DataGateTunManager.Enums;

namespace DataGateTunManager;

public static class CommandDispatcher
{
    public static async Task<ExitCode> RunAsync(
        string[] args,
        TunManager manager,
        ILogger logger,
        CancellationToken ct)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return ExitCode.InvalidArgs;
        }

        var cmd = args[0].Trim().ToLowerInvariant();

        if (!IsAdministrator())
        {
            logger.Error("Administrator privileges are required.");
            return ExitCode.NotAdmin;
        }

        return cmd switch
        {
            "install" => await manager.InstallAsync(ct),
            "uninstall" => await manager.UninstallAsync(ct),
            "status" => await manager.StatusAsync(ct),
            _ => ExitCode.InvalidArgs
        };
    }

    private static void PrintUsage()
    {
        Console.WriteLine("""
                          Usage:
                            DataGateTunManager install   [options]
                            DataGateTunManager uninstall
                            DataGateTunManager status

                          Options (install):
                            -n, --name <adapterName>     Adapter name (default from config)
                            -t, --type <tunnelType>      Tunnel type (default: DataGate)
                            --wintun <path>              Path to wintun.dll
                          """);
    }

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }
}