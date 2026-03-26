using DependencyAutomation.Domain.Entities;

namespace DependencyAutomation.Application.Models;

public sealed class AutomationRunSummary
{
    public required IReadOnlyList<RepositoryRunResult> Results { get; init; }
    public int Succeeded => Results.Count(r => r.PullRequestUrl is not null && r.Error is null);
    public int Failed => Results.Count(r => r.Error is not null);
}
