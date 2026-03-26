using System.Text.Json;
using DependencyAutomation.Application.Abstractions;
using DependencyAutomation.Domain.Entities;

namespace DependencyAutomation.Infrastructure.Services;

public sealed class JsonRepositoryStore(string filePath) : IRepositoryStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public async Task<IReadOnlyList<RepositoryConfig>> GetAllAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(filePath))
        {
            return [];
        }

        await using var stream = File.OpenRead(filePath);
        var repos = await JsonSerializer.DeserializeAsync<List<RepositoryConfig>>(stream, JsonOptions, cancellationToken);
        return repos ?? [];
    }

    public async Task SaveAllAsync(IReadOnlyCollection<RepositoryConfig> repositories, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        await using var stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, repositories, JsonOptions, cancellationToken);
    }
}
