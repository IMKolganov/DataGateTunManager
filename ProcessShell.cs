using System.Diagnostics;

namespace DataGateTunManager;

public sealed class ProcessShell : IProcessShell
{
    public ILogger Logger { get; }

    public ProcessShell(ILogger logger)
    {
        Logger = logger;
    }

    public async Task<int> RunAsync(string fileName, string arguments, CancellationToken ct)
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

        try
        {
            using var p = Process.Start(psi);
            if (p is null)
            {
                Logger.Error($"Failed to start process: {fileName}");
                return -1;
            }

            var stdoutTask = p.StandardOutput.ReadToEndAsync(ct);
            var stderrTask = p.StandardError.ReadToEndAsync(ct);

            await p.WaitForExitAsync(ct);

            var stdout = await stdoutTask;
            var stderr = await stderrTask;

            if (!string.IsNullOrWhiteSpace(stdout)) Logger.Info(stdout.TrimEnd());
            if (!string.IsNullOrWhiteSpace(stderr)) Logger.Error(stderr.TrimEnd());

            return p.ExitCode;
        }
        catch (OperationCanceledException)
        {
            Logger.Error("Operation cancelled.");
            return -1;
        }
        catch (Exception ex)
        {
            Logger.Error($"Process failed: {ex.Message}");
            return -1;
        }
    }
}