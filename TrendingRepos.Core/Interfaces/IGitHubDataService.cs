using TrendingRepos.Core.Models;

namespace TrendingRepos.Core.Interfaces;

public interface IGitHubDataService
{
    Task<IReadOnlyList<RepoSnapshot>> GetRepoSnapshotsAsync(CancellationToken ct = default);
}
