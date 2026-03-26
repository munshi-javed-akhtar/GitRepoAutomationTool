using DependencyAutomation.Domain.Entities;

namespace DependencyAutomation.Application.Abstractions;

public interface IPullRequestClient
{
    Task<string?> CreatePullRequestAsync(RepositoryConfig repo, string sourceBranch, string targetBranch, string version, CancellationToken cancellationToken);
}
