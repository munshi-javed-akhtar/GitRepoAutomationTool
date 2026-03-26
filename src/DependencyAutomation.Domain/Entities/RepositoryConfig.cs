namespace DependencyAutomation.Domain.Entities;

public sealed class RepositoryConfig
{
    public required string ProjectName { get; init; }
    public required string RepositoryUrl { get; init; }
    public string? LocalPath { get; init; }
    public string DefaultBranch { get; init; } = "main";
}
