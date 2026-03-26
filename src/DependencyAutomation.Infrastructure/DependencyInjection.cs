using DependencyAutomation.Application.Abstractions;
using DependencyAutomation.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DependencyAutomation.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var dataPath = Path.Combine(AppContext.BaseDirectory, "data", "repositories.json");
        var workspacePath = configuration["WorkspacePath"] ?? Path.Combine(AppContext.BaseDirectory, "workspace");
        var gitUser = configuration["Git:Username"];
        var gitToken = configuration["Git:Token"];
        var gitHubOwner = configuration["GitHub:Owner"] ?? string.Empty;
        var gitHubToken = configuration["GitHub:Token"] ?? string.Empty;

        services.AddSingleton<IRepositoryStore>(_ => new JsonRepositoryStore(dataPath));
        services.AddSingleton<IGitClient>(_ => new LibGit2SharpClient(workspacePath, gitUser, gitToken));
        services.AddSingleton<ICsprojUpdater, CsprojUpdater>();
        services.AddSingleton<IBuildRunner, DotnetBuildRunner>();
        services.AddHttpClient();
        services.AddSingleton<IPullRequestClient>(sp =>
            new GitHubPullRequestClient(sp.GetRequiredService<IHttpClientFactory>().CreateClient(), gitHubOwner, gitHubToken));

        return services;
    }
}
