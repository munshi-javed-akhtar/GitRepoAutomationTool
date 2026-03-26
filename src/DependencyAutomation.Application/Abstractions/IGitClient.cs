using DependencyAutomation.Domain.Entities;

namespace DependencyAutomation.Application.Abstractions;

public interface IGitClient
{
    Task<string> SyncAsync(RepositoryConfig repo, CancellationToken cancellationToken);
    Task CheckoutBranchAsync(string localPath, string branchName, string baseBranch, CancellationToken cancellationToken);
    Task CommitAndPushAsync(string localPath, string message, string branchName, CancellationToken cancellationToken);
}
