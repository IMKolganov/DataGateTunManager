namespace DataGateTunManager.Enums;

public enum ExitCode
{
    Ok = 0,
    InvalidArgs = 2,
    NotAdmin = 5,
    NotFound = 10,
    DependencyMissing = 20,
    OperationFailed = 30,
    Cancelled = 40,
    Fatal = 50
}