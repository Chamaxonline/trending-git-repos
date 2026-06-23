# TrendingRepos — GitHub Trending Repos Tracker

Serverless pipeline built on **.NET 8 Azure Functions v4 (isolated worker)** that polls a GitHub
org/user, computes a weighted trend score for every repository, and persists snapshots to
Cosmos DB for downstream querying.

---

## Architecture

```
┌────────────────────────────┐
│  GitHubPollerFunction      │  TimerTrigger  (every 30 min)
│  • Octokit.NET → GitHub    │
│    REST API v3             │
│  • Emits RepoSnapshotEvent │
└────────────┬───────────────┘
             │ Service Bus queue: repo-snapshots
             ▼
┌────────────────────────────┐
│  ServiceBusDispatcherFn    │  ServiceBusTrigger
│  • Validates & enriches    │
│  • Re-publishes to scoring │
│    queue                   │
└────────────┬───────────────┘
             │ Service Bus queue: repo-scoring
             ▼
┌────────────────────────────┐
│  TrendScorerFunction       │  ServiceBusTrigger
│  • Reads previous snapshot │
│    from Cosmos DB          │
│  • Computes weighted delta │
│  • Upserts to Cosmos DB    │
└────────────────────────────┘
             │
             ▼
    ┌─────────────────┐
    │  Cosmos DB      │
    │  TrendingRepos  │
    │  / RepoSnapshot │
    └─────────────────┘
```

### Scoring Formula

```
score = Δstars × 2  +  Δforks × 1.5  +  Δcommits₂₄h × 3  +  openPRs × 1
```

On the very first snapshot for a repo (no previous baseline), absolute values are used.

---

## Projects

| Project | Type | Purpose |
|---------|------|---------|
| `TrendingRepos.Core` | Class library | Models, interfaces, `GitHubDataService`, `TrendScorerService` |
| `TrendingRepos.Functions` | Azure Functions v4 (isolated) | Ingestion pipeline (Poller → Dispatcher → Scorer) |
| `TrendingRepos.MCP` _(planned)_ | MCP server | Expose scored data to AI agents via MCP protocol |

---

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Azure Functions Core Tools v4](https://learn.microsoft.com/azure/azure-functions/functions-run-local)
- [Azurite](https://learn.microsoft.com/azure/storage/common/storage-use-azurite) (local storage emulator)
- Azure Service Bus namespace with queues: `repo-snapshots`, `repo-scoring`
- Azure Cosmos DB account (or emulator) with database `TrendingRepos` and container `RepoSnapshots` (partition key: `/repoFullName`)

---

## Local Development

1. **Copy and fill in secrets**

   ```bash
   cp TrendingRepos.Functions/local.settings.json.example TrendingRepos.Functions/local.settings.json
   # edit local.settings.json — never commit this file
   ```

2. **Restore & build**

   ```bash
   dotnet restore
   dotnet build
   ```

3. **Start the Function host**

   ```bash
   cd TrendingRepos.Functions
   func start
   ```

---

## Configuration Reference

| Key | Description |
|-----|-------------|
| `GitHubPAT` | GitHub Personal Access Token (needs `repo` scope) |
| `GitHubOrgOrUser` | GitHub username or organisation to track |
| `ServiceBusConnectionString` | Azure Service Bus connection string |
| `ServiceBusQueueName` | Intake queue name (default: `repo-snapshots`) |
| `ServiceBusScoringQueueName` | Scoring queue name (default: `repo-scoring`) |
| `CosmosDbConnectionString` | Cosmos DB connection string |
| `CosmosDbDatabaseName` | Cosmos DB database name (default: `TrendingRepos`) |
| `CosmosDbContainerName` | Cosmos DB container name (default: `RepoSnapshots`) |

---

## Adding the MCP Server (`TrendingRepos.MCP`)

The MCP project will expose scored repo data to AI agents (e.g. Claude) via the
[Model Context Protocol](https://modelcontextprotocol.io). Planned tools:

- `get_top_trending` — return the top-N repos by `trendScore`
- `get_repo_history` — time-series snapshots for a specific repo
- `compare_repos` — side-by-side delta comparison

To add the project later:

```bash
dotnet new classlib -n TrendingRepos.MCP -f net8.0
dotnet sln add TrendingRepos.MCP/TrendingRepos.MCP.csproj
```
