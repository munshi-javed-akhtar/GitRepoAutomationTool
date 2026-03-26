using System.Xml.Linq;
using DependencyAutomation.Application.Abstractions;

namespace DependencyAutomation.Infrastructure.Services;

public sealed class CsprojUpdater : ICsprojUpdater
{
    public Task<bool> UpdatePackageVersionAsync(string repositoryPath, string packageId, string version, CancellationToken cancellationToken)
    {
        var csprojPath = Path.Combine(repositoryPath, "common", "common.csproj");
        if (!File.Exists(csprojPath))
        {
            return Task.FromResult(false);
        }

        var document = XDocument.Load(csprojPath);
        var packageReference = document.Descendants("PackageReference")
            .FirstOrDefault(x => string.Equals((string?)x.Attribute("Include"), packageId, StringComparison.OrdinalIgnoreCase));

        if (packageReference is null)
        {
            return Task.FromResult(false);
        }

        var currentVersion = (string?)packageReference.Attribute("Version");
        if (string.Equals(currentVersion, version, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(false);
        }

        packageReference.SetAttributeValue("Version", version);
        document.Save(csprojPath);
        return Task.FromResult(true);
    }
}
