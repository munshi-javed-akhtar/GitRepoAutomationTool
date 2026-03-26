namespace DependencyAutomation.Domain.ValueObjects;

public sealed class ExecutionRequest
{
    public required string Version { get; init; }
    public required string BaseBranchName { get; init; }
    public int MaxParallelism { get; init; } = 4;
}
