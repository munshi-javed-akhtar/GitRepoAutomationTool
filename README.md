# Multi-Repository Dependency Upgrade Automation Tool

A production-oriented **.NET 10** automation platform (with **HTML UI via Razor Pages**) that upgrades a shared dependency (`xyz.api`) across many repositories, validates each repo via restore/build/test, pushes only successful updates, and opens GitHub pull requests automatically.

---

## 1) What this tool solves

When you manage many connectors/services that all reference the same shared package, manual upgrades are slow and error-prone. This app automates the complete flow per repository:

1. Sync latest source (`clone` or `pull/fetch/reset`).
2. Create a dedicated update branch.
3. Update `common/common.csproj` package reference for `xyz.api` using XML parsing.
4. Run `dotnet restore`, `dotnet build`, `dotnet test`.
5. If successful, commit + push.
6. Open a GitHub PR.
7. Show status/logs in UI for every repo.

---

## 2) Core Features (Mapped to your requirements)

### Repository management
- Add repositories with:
  - Repository URL
  - Project name (`connector.adonis`, `connector.bonotel`, etc.)
  - Optional local path
- Persisted in JSON file (`repositories.json`) through infrastructure store service.

### Sync Latest
- One action for all repositories.
- If local repo does not exist: clone.
- If exists: fetch and hard reset to configured default branch.
- PAT support via configured Git credentials.

### Version update (XML-safe)
- Input: target package version (example `3.0.227`).
- Target path: `common/common.csproj`.
- Updates:
  ```xml
  <PackageReference Include="xyz.api" Version="x.x.x" />
  ```
  using `System.Xml.Linq` (safe XML update, not string replace).

### Branch management
- Input: base branch token (example `SCN-11258`).
- Generated branch:
  - `{BaseBranchName}_{ProjectNameSuffix}`
  - Example: `SCN-11258_adonis`

### Build/Test gate
- Runs in order:
  - `dotnet restore`
  - `dotnet build --no-restore`
  - `dotnet test --no-build`
- If any command fails:
  - push is skipped for that repo
  - repo marked failed
  - logs captured in UI

### Git + PR automation
- On success:
  - commit changes
  - push branch to remote
  - create GitHub PR with:
    - title: `Update xyz.api to {version}`
    - source: generated branch
    - target: main/master (configured per repo)

### UI
- HTML-based Razor Pages UI (no WPF).
- Includes:
  - Inputs: version + base branch name
  - Buttons: Sync Latest + Update Version
  - Add-repository form
  - Grid with per-repo status (sync/update/build/test/PR/error)
  - Logs panel for detailed output

---

## 3) UI Design Example (Wireframe)

Below is a practical UI layout example of the current design and intended behavior:

```text
+----------------------------------------------------------------------------------+
| Multi-Repository Dependency Upgrade Automation                                   |
+----------------------------------------------------------------------------------+
| Settings                                                                         |
| [DLL Version: 3.0.227] [Base Branch Name: SCN-11258] [Update Version] [Sync]    |
+----------------------------------------------------------------------------------+
| Add Repository                                                                    |
| [Project Name] [Repo URL] [Optional Local Path] [Add]                            |
+----------------------------------------------------------------------------------+
| Repository Status                                                                 |
| Project            | Sync | Update | Build/Test | PR        | Error              |
| connector.adonis   |  ✅   |   ✅    |    ✅      | Open PR   |                    |
| connector.bonotel  |  ✅   |   ✅    |    ❌      |          | test failed         |
+----------------------------------------------------------------------------------+
| Logs                                                                              |
| [connector.adonis] Repository synced...                                           |
| [connector.adonis] > dotnet restore                                               |
| [connector.bonotel] Build/test failed. Push skipped.                              |
+----------------------------------------------------------------------------------+
```

### UI states to support
- **Idle**: no run yet.
- **Running**: progress indicator + streaming logs (recommended enhancement).
- **Completed**: summary counts (Success/Failed) + PR links.
- **Failed repo**: red status, error reason, logs preserved.

### UX recommendations (production)
- Disable action buttons while run is active.
- Add top-level progress bar (e.g., `7/23 repositories done`).
- Add per-repo collapsible logs.
- Add retry button for failed repos only.

---

## 4) Architecture (Clean Architecture)

```text
src/
  DependencyAutomation.Web            # UI Layer (Razor Pages / HTML)
  DependencyAutomation.Application    # Use-cases + orchestration
  DependencyAutomation.Domain         # Entities/value objects
  DependencyAutomation.Infrastructure # Git, XML, Process runner, JSON store, PR API
tests/
  DependencyAutomation.Application.Tests
```

### Layer responsibilities

#### Domain
- `RepositoryConfig`: repo metadata.
- `RepositoryRunResult`: run outcome and status fields.
- `ExecutionRequest`: version + branch name + parallelism.

#### Application
- Interfaces (`IGitClient`, `ICsprojUpdater`, `IBuildRunner`, `IPullRequestClient`, `IRepositoryStore`).
- `DependencyUpgradeOrchestrator`: the primary workflow engine.
- Per-repo isolation and throttled parallel execution (`SemaphoreSlim` with max parallelism).

#### Infrastructure
- `LibGit2SharpClient`: clone/fetch/reset/branch/commit/push.
- `CsprojUpdater`: XML-based package version update.
- `DotnetBuildRunner`: executes restore/build/test and captures output.
- `GitHubPullRequestClient`: creates PRs via GitHub REST API.
- `JsonRepositoryStore`: persistent repo config.
- `WindowsCredentialSecretProvider`: DPAPI helper for encrypted secrets.

#### Web
- Razor Pages (`Index`) for forms, status grid, logs.
- Dependency injection wiring through infrastructure extension.

---

## 5) End-to-end Execution Flow

For each repository in config:

1. Sync local repo.
2. Checkout generated branch.
3. Update `xyz.api` version in `common/common.csproj`.
4. Run restore/build/test.
5. If pass -> commit/push.
6. Create GitHub PR.
7. Update UI status row and logs.

Failures are isolated: one repository failing does **not** stop others.

---

## 6) Configuration

`src/DependencyAutomation.Web/appsettings.json`:

```json
{
  "WorkspacePath": "./workspace",
  "Git": {
    "Username": "",
    "Token": ""
  },
  "GitHub": {
    "Owner": "",
    "Token": ""
  }
}
```

### Notes
- `Git:Token`: PAT for clone/fetch/push (if HTTPS auth is used).
- `GitHub:Token`: PAT with permission to create PRs.
- Recommended: load secrets from environment variables / secret manager, not plain text files.

---

## 7) Security Guidance

- Avoid committing tokens into source control.
- Use secure secret providers in deployment:
  - Windows Credential Manager / DPAPI
  - CI secret store (GitHub Actions Secrets)
  - Cloud secret manager (Azure Key Vault / AWS Secrets Manager)
- Rotate tokens periodically and use least privilege scopes.

---

## 8) CI Orchestration

Included workflow: `.github/workflows/ci.yml`
- Trigger: push + pull_request
- Steps:
  1. checkout
  2. setup .NET 10
  3. restore
  4. build
  5. test

This provides automated validation for code changes and guardrails for reliability.

---

## 9) Run Locally

```bash
dotnet restore DependencyAutomation.sln
dotnet run --project src/DependencyAutomation.Web
```

Open browser at the URL printed by ASP.NET runtime.

---

## 10) Example Operational Playbook

1. Add all target repositories in UI.
2. Click **Sync Latest** and verify all repos sync.
3. Set version to `3.0.227` and branch token to `SCN-11258`.
4. Click **Update Version**.
5. Review grid:
   - successful rows must show PR link
   - failed rows show errors and logs
6. Re-run only failed repositories after fixes (recommended future enhancement).

---

## 11) Known Enhancements for Enterprise Scale

- Add cancellation token support from UI (Stop button).
- Add background job queue for long runs.
- Add SignalR for real-time progress streaming.
- Add support for both `main` and `master` auto-detection.
- Add policy-based retries for transient git/network failures.
- Add richer test result parsing (pass/fail counts).
- Add audit trail persistence (run history table).

---

## 12) Technology Stack

- .NET 10
- ASP.NET Core Razor Pages (HTML UI)
- LibGit2Sharp
- System.Xml.Linq
- HttpClient
- xUnit (tests)
- GitHub Actions (CI)

