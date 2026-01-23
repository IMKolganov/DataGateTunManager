using System.Diagnostics;

namespace DataGateTunManager;

public sealed class ProcessShell : IProcessShell
{
    private readonly ILogger _logger;

    public ProcessShell(ILogger logger) => _logger = logger;

    public async Task<ProcessResult> RunAsync(string fileName, string arguments, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var p = Process.Start(psi);
        if (p is null)
            return new ProcessResult(-1, "", $"Failed to start process: {fileName}");

        var stdoutTask = p.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = p.StandardError.ReadToEndAsync(ct);

        await p.WaitForExitAsync(ct);

        var stdout = await stdoutTask;
        var stderr = await stderrTask;

        if (!string.IsNullOrWhiteSpace(stdout)) _logger.Info(stdout.TrimEnd());
        if (!string.IsNullOrWhiteSpace(stderr)) _logger.Error(stderr.TrimEnd());

        return new ProcessResult(p.ExitCode, stdout, stderr);
    }
}