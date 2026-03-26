using System.Diagnostics;
using System.Text;
using DependencyAutomation.Application.Abstractions;

namespace DependencyAutomation.Infrastructure.Services;

public sealed class DotnetBuildRunner : IBuildRunner
{
    public async Task<(bool Success, string Output)> RunRestoreBuildTestAsync(string workingDirectory, CancellationToken cancellationToken)
    {
        var output = new StringBuilder();
        foreach (var command in new[] { "restore", "build --no-restore", "test --no-build" })
        {
            var result = await RunProcessAsync("dotnet", command, workingDirectory, cancellationToken);
            output.AppendLine($"> dotnet {command}");
            output.AppendLine(result.Output);
            if (!result.Success)
            {
                return (false, output.ToString());
            }
        }

        return (true, output.ToString());
    }

    private static async Task<(bool Success, string Output)> RunProcessAsync(string fileName, string args, string workingDirectory, CancellationToken ct)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                WorkingDirectory = workingDirectory,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            }
        };

        process.Start();
        var stdout = await process.StandardOutput.ReadToEndAsync(ct);
        var stderr = await process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);

        var output = string.IsNullOrWhiteSpace(stderr) ? stdout : $"{stdout}\n{stderr}";
        return (process.ExitCode == 0, output);
    }
}
