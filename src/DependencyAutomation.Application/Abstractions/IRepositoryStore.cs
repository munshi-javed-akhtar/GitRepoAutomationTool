using DependencyAutomation.Domain.Entities;

namespace DependencyAutomation.Application.Abstractions;

public interface IRepositoryStore
{
    Task<IReadOnlyList<RepositoryConfig>> GetAllAsync(CancellationToken cancellationToken);
    Task SaveAllAsync(IReadOnlyCollection<RepositoryConfig> repositories, CancellationToken cancellationToken);
}
