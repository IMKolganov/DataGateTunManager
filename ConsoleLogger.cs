namespace DataGateTunManager;

public sealed class ConsoleLogger : ILogger
{
    public void Info(string message) => Console.WriteLine(message);
    public void Error(string message) => Console.Error.WriteLine(message);
}