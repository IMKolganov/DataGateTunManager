namespace DataGateTunManager;

public interface IProcessShell
{
    ILogger Logger { get; }
    Task<int> RunAsync(string fileName, string arguments, CancellationToken ct);
}