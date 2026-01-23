namespace DataGateTunManager;

public sealed record ProcessResult(int ExitCode, string StdOut, string StdErr);

public interface IProcessShell
{
    Task<ProcessResult> RunAsync(string fileName, string arguments, CancellationToken ct);
}