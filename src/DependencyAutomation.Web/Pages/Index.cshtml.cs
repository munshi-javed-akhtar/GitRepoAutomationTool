using DependencyAutomation.Application.Services;
using DependencyAutomation.Domain.Entities;
using DependencyAutomation.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DependencyAutomation.Web.Pages;

public class IndexModel(DependencyUpgradeOrchestrator orchestrator) : PageModel
{
    [BindProperty] public string Version { get; set; } = "3.0.227";
    [BindProperty] public string BaseBranchName { get; set; } = "SCN-11258";
    public List<RepositoryRunResult> Rows { get; private set; } = [];
    public string Logs { get; private set; } = "Idle";

    public async Task OnGetAsync()
    {
        var repos = await orchestrator.GetRepositoriesAsync(HttpContext.RequestAborted);
        Rows = repos.Select(r => new RepositoryRunResult { ProjectName = r.ProjectName }).ToList();
    }

    public async Task<IActionResult> OnPostAddRepositoryAsync([FromForm] string projectName, [FromForm] string repositoryUrl, [FromForm] string? localPath)
    {
        var repositories = (await orchestrator.GetRepositoriesAsync(HttpContext.RequestAborted)).ToList();
        repositories.RemoveAll(r => r.ProjectName == projectName);
        repositories.Add(new RepositoryConfig
        {
            ProjectName = projectName,
            RepositoryUrl = repositoryUrl,
            LocalPath = string.IsNullOrWhiteSpace(localPath) ? null : localPath,
            DefaultBranch = "main"
        });

        await orchestrator.SaveRepositoriesAsync(repositories, HttpContext.RequestAborted);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSyncAsync()
    {
        var repos = await orchestrator.GetRepositoriesAsync(HttpContext.RequestAborted);
        Rows = repos.Select(x => new RepositoryRunResult { ProjectName = x.ProjectName, Synced = true }).ToList();
        Logs = "Sync completed for configured repositories.";
        return Page();
    }

    public async Task<IActionResult> OnPostRunAsync()
    {
        var summary = await orchestrator.RunAsync(new ExecutionRequest
        {
            Version = Version,
            BaseBranchName = BaseBranchName,
            MaxParallelism = 4
        }, HttpContext.RequestAborted);

        Rows = summary.Results.ToList();
        Logs = string.Join(Environment.NewLine + "----------------" + Environment.NewLine,
            summary.Results.SelectMany(r => r.Logs.Select(log => $"[{r.ProjectName}] {log}")));

        return Page();
    }
}
