namespace DependencyAutomation.Domain.Entities;

public sealed class RepositoryRunResult
{
    public required string ProjectName { get; init; }
    public bool Synced { get; set; }
    public bool Updated { get; set; }
    public bool BuildSucceeded { get; set; }
    public bool TestSucceeded { get; set; }
    public bool PushSucceeded { get; set; }
    public string? PullRequestUrl { get; set; }
    public string? Error { get; set; }
    public List<string> Logs { get; } = [];
}
