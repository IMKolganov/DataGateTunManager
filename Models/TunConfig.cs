using System.Text.Json;

namespace DataGateTunManager.Models;


public sealed record TunConfig(string AdapterName, string TunnelType)
{
    public static TunConfig Load(string baseDir)
    {
        var path = Path.Combine(baseDir, "tunmgr.json");
        if (!File.Exists(path))
            return new TunConfig("DataGate TUN", "DataGate");

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<TunConfig>(json)
               ?? new TunConfig("DataGate TUN", "DataGate");
    }
}