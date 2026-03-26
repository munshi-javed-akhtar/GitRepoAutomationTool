using System.Threading;
using DependencyAutomation.Application.Abstractions;
using DependencyAutomation.Application.Models;
using DependencyAutomation.Domain.Entities;
using DependencyAutomation.Domain.ValueObjects;
using Microsoft.Extensions.Logging;

namespace DependencyAutomation.Application.Services;

public sealed class DependencyUpgradeOrchestrator(
    IRepositoryStore repositoryStore,
    IGitClient gitClient,
    ICsprojUpdater csprojUpdater,
    IBuildRunner buildRunner,
    IPullRequestClient pullRequestClient,
    ILogger<DependencyUpgradeOrchestrator> logger)
{
    public async Task<IReadOnlyList<RepositoryConfig>> GetRepositoriesAsync(CancellationToken cancellationToken)
        => await repositoryStore.GetAllAsync(cancellationToken);

    public async Task SaveRepositoriesAsync(IReadOnlyCollection<RepositoryConfig> repositories, CancellationToken cancellationToken)
        => await repositoryStore.SaveAllAsync(repositories, cancellationToken);

    public async Task<AutomationRunSummary> RunAsync(ExecutionRequest request, CancellationToken cancellationToken)
    {
        var repos = await repositoryStore.GetAllAsync(cancellationToken);
        var throttler = new SemaphoreSlim(request.MaxParallelism);
        var tasks = repos.Select(async repo =>
        {
            await throttler.WaitAsync(cancellationToken);
            try
            {
                return await ProcessRepositoryAsync(repo, request, cancellationToken);
            }
            finally
            {
                throttler.Release();
            }
        });

        var results = await Task.WhenAll(tasks);
        return new AutomationRunSummary { Results = results.OrderBy(r => r.ProjectName).ToArray() };
    }

    private async Task<RepositoryRunResult> ProcessRepositoryAsync(RepositoryConfig repo, ExecutionRequest request, CancellationToken ct)
    {
        var result = new RepositoryRunResult { ProjectName = repo.ProjectName };
        var branchName = $"{request.BaseBranchName}_{repo.ProjectName.Replace("connector.", string.Empty)}";

        try
        {
            var localPath = await gitClient.SyncAsync(repo, ct);
            result.Synced = true;
            result.Logs.Add("Repository synced.");

            await gitClient.CheckoutBranchAsync(localPath, branchName, repo.DefaultBranch, ct);
            result.Logs.Add($"Checked out branch {branchName}.");

            var changed = await csprojUpdater.UpdatePackageVersionAsync(localPath, "xyz.api", request.Version, ct);
            result.Updated = changed;

            if (!changed)
            {
                result.Error = "Package xyz.api not found or already up-to-date.";
                return result;
            }

            var (success, output) = await buildRunner.RunRestoreBuildTestAsync(localPath, ct);
            result.Logs.Add(output);
            result.BuildSucceeded = success;
            result.TestSucceeded = success;

            if (!success)
            {
                result.Error = "Build/test failed. Push skipped.";
                return result;
            }

            await gitClient.CommitAndPushAsync(localPath, $"Update xyz.api to {request.Version}", branchName, ct);
            result.PushSucceeded = true;

            var prUrl = await pullRequestClient.CreatePullRequestAsync(repo, branchName, repo.DefaultBranch, request.Version, ct);
            result.PullRequestUrl = prUrl;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed processing repository {ProjectName}", repo.ProjectName);
            result.Error = ex.Message;
            result.Logs.Add(ex.ToString());
        }

        return result;
    }
}
