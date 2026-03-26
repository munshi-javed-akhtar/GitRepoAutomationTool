using DependencyAutomation.Application.Abstractions;
using DependencyAutomation.Domain.Entities;
using LibGit2Sharp;
using LibGit2Sharp.Handlers;

namespace DependencyAutomation.Infrastructure.Services;

public sealed class LibGit2SharpClient : IGitClient
{
    private readonly string _workspaceRoot;
    private readonly string? _username;
    private readonly string? _token;
    private readonly CredentialsHandler _credentials;

    public LibGit2SharpClient(string workspaceRoot, string? username, string? token)
    {
        _workspaceRoot = workspaceRoot;
        _username = username;
        _token = token;
        _credentials = (_, _, _) =>
            new UsernamePasswordCredentials { Username = _username ?? "oauth2", Password = _token ?? string.Empty };
    }

    public Task<string> SyncAsync(RepositoryConfig repo, CancellationToken cancellationToken)
    {
        var localPath = repo.LocalPath ?? Path.Combine(_workspaceRoot, repo.ProjectName);
        if (!Repository.IsValid(localPath))
        {
            var cloneOptions = new CloneOptions();
            cloneOptions.FetchOptions.CredentialsProvider = _credentials;

            Repository.Clone(repo.RepositoryUrl, localPath, cloneOptions);
            return Task.FromResult(localPath);
        }

        using var repository = new Repository(localPath);
        Commands.Fetch(repository, "origin", new string[0], new FetchOptions { CredentialsProvider = _credentials }, null);
        var remoteBranch = repository.Branches[$"origin/{repo.DefaultBranch}"];
        Commands.Checkout(repository, repo.DefaultBranch);
        repository.Reset(ResetMode.Hard, remoteBranch.Tip);
        return Task.FromResult(localPath);
    }

    public Task CheckoutBranchAsync(string localPath, string branchName, string baseBranch, CancellationToken cancellationToken)
    {
        using var repository = new Repository(localPath);
        var existing = repository.Branches[branchName];
        if (existing is not null)
        {
            repository.Branches.Remove(existing);
        }

        var baseRef = repository.Branches[baseBranch] ?? repository.Branches[$"origin/{baseBranch}"];
        var branch = repository.CreateBranch(branchName, baseRef.Tip);
        Commands.Checkout(repository, branch);
        return Task.CompletedTask;
    }

    public Task CommitAndPushAsync(string localPath, string message, string branchName, CancellationToken cancellationToken)
    {
        using var repository = new Repository(localPath);
        Commands.Stage(repository, "*");
        if (!repository.RetrieveStatus().IsDirty)
        {
            return Task.CompletedTask;
        }

        var signature = new Signature("dependency-bot", "dependency-bot@example.com", DateTimeOffset.UtcNow);
        repository.Commit(message, signature, signature);
        repository.Network.Push(repository.Head, new PushOptions { CredentialsProvider = _credentials });
        return Task.CompletedTask;
    }
}
