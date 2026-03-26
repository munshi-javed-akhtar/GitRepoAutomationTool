namespace DependencyAutomation.Application.Abstractions;

public interface ICsprojUpdater
{
    Task<bool> UpdatePackageVersionAsync(string repositoryPath, string packageId, string version, CancellationToken cancellationToken);
}
