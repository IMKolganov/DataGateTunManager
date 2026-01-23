using System.Runtime.InteropServices;
using DataGateTunManager.Models;

namespace DataGateTunManager;

public sealed record AppEnvironment(
    string BaseDir,
    string AdapterName,
    string TunnelType,
    string WintunDllPath,
    string WintunInfPath
)
{
    public static AppEnvironment Create() =>
        Create(Array.Empty<string>());

    public static AppEnvironment Create(string[] args)
    {
        var baseDir = AppContext.BaseDirectory;
        var cfg = TunConfig.Load(baseDir);

        // Defaults from config
        var adapterName = string.IsNullOrWhiteSpace(cfg.AdapterName) ? "DataGate TUN" : cfg.AdapterName;
        var tunnelType = string.IsNullOrWhiteSpace(cfg.TunnelType) ? "DataGate" : cfg.TunnelType;

        // Default wintun path: runtimes/<rid>/native/wintun.dll
        var defaultRid = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "amd64",
            Architecture.X86 => "x86",
            Architecture.Arm64 => "arm64",
            Architecture.Arm => "arm",
            _ => throw new NotSupportedException($"Unsupported architecture: {RuntimeInformation.ProcessArchitecture}")
        };

        var wintunPath = Path.Combine(baseDir, "wintun", defaultRid, "wintun.dll");
        var wintunInf = Path.Combine(baseDir, "wintun", "amd64", "wintun.inf");

        // CLI overrides
        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i].Trim();

            switch (a.ToLowerInvariant())
            {
                case "--name":
                case "-n":
                    if (i + 1 < args.Length)
                        adapterName = args[++i];
                    break;

                case "--type":
                case "-t":
                    if (i + 1 < args.Length)
                        tunnelType = args[++i];
                    break;

                case "--wintun":
                    if (i + 1 < args.Length)
                        wintunPath = Path.GetFullPath(args[++i]);
                    break;

                case "--base-dir":
                    if (i + 1 < args.Length)
                    {
                        baseDir = Path.GetFullPath(args[++i]);

                        // Re-read config from new base dir
                        cfg = TunConfig.Load(baseDir);

                        adapterName = string.IsNullOrWhiteSpace(cfg.AdapterName) ? "DataGate TUN" : cfg.AdapterName;
                        tunnelType = string.IsNullOrWhiteSpace(cfg.TunnelType) ? "DataGate" : cfg.TunnelType;

                        // Rebuild default wintun path for new base dir
                        wintunPath = Path.Combine(baseDir, "wintun", defaultRid, "wintun.dll");
                    }
                    break;
            }
        }

        return new AppEnvironment(
            BaseDir: baseDir,
            AdapterName: adapterName,
            TunnelType: tunnelType,
            WintunDllPath: wintunPath,
            WintunInfPath: wintunInf
        );
    }
}
