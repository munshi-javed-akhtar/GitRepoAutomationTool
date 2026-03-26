using DependencyAutomation.Application.Abstractions;
using DependencyAutomation.Application.Services;
using DependencyAutomation.Domain.Entities;
using DependencyAutomation.Domain.ValueObjects;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace DependencyAutomation.Application.Tests;

public class DependencyUpgradeOrchestratorTests
{
    [Fact]
    public async Task RunAsync_ReturnsError_WhenPackageNotUpdated()
    {
        var store = new FakeStore();
        var orchestrator = new DependencyUpgradeOrchestrator(
            store,
            new FakeGitClient(),
            new FakeCsprojUpdater(false),
            new FakeBuildRunner(),
            new FakePrClient(),
            NullLogger<DependencyUpgradeOrchestrator>.Instance);

        var result = await orchestrator.RunAsync(new ExecutionRequest
        {
            Version = "3.0.227",
            BaseBranchName = "SCN-1"
        }, CancellationToken.None);

        Assert.Single(result.Results);
        Assert.NotNull(result.Results[0].Error);
    }

    private sealed class FakeStore : IRepositoryStore
    {
        private readonly List<RepositoryConfig> _repos = [new() { ProjectName = "connector.adonis", RepositoryUrl = "https://github.com/org/connector.adonis.git", DefaultBranch = "main" }];
        public Task<IReadOnlyList<RepositoryConfig>> GetAllAsync(CancellationToken cancellationToken) => Task.FromResult((IReadOnlyList<RepositoryConfig>)_repos);
        public Task SaveAllAsync(IReadOnlyCollection<RepositoryConfig> repositories, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FakeGitClient : IGitClient
    {
        public Task<string> SyncAsync(RepositoryConfig repo, CancellationToken cancellationToken) => Task.FromResult("/tmp/repo");
        public Task CheckoutBranchAsync(string localPath, string branchName, string baseBranch, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task CommitAndPushAsync(string localPath, string message, string branchName, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FakeCsprojUpdater(bool changed) : ICsprojUpdater
    {
        public Task<bool> UpdatePackageVersionAsync(string repositoryPath, string packageId, string version, CancellationToken cancellationToken) => Task.FromResult(changed);
    }

    private sealed class FakeBuildRunner : IBuildRunner
    {
        public Task<(bool Success, string Output)> RunRestoreBuildTestAsync(string workingDirectory, CancellationToken cancellationToken)
            => Task.FromResult((true, "ok"));
    }

    private sealed class FakePrClient : IPullRequestClient
    {
        public Task<string?> CreatePullRequestAsync(RepositoryConfig repo, string sourceBranch, string targetBranch, string version, CancellationToken cancellationToken)
            => Task.FromResult<string?>("https://example/pr");
    }
}
