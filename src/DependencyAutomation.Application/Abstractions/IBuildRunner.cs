namespace DependencyAutomation.Application.Abstractions;

public interface IBuildRunner
{
    Task<(bool Success, string Output)> RunRestoreBuildTestAsync(string workingDirectory, CancellationToken cancellationToken);
}
