using DataGateTunManager;
using DataGateTunManager.Enums;

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

Console.WriteLine("DataGateTunManager started.");

try
{
    var env = AppEnvironment.Create(args);
    var logger = new ConsoleLogger();
    var shell = new ProcessShell(logger);
    var wintun = new WintunApi(logger, env.WintunDllPath);
    var manager = new TunManager(shell, env, wintun, logger);

    var result = await CommandDispatcher.RunAsync(args, manager, logger, cts.Token);
    return (int)result;
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Cancelled.");
    return (int)ExitCode.Cancelled;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Fatal: {ex.Message}");
    return (int)ExitCode.Fatal;
}