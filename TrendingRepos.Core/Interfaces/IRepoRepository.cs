using TrendingRepos.Core.Models;

namespace TrendingRepos.Core.Interfaces;

public interface IRepoRepository
{
    Task<RepoSnapshot?> GetLatestAsync(string repoFullName, CancellationToken ct = default);
    Task UpsertAsync(RepoSnapshot snapshot, CancellationToken ct = default);
    Task<IReadOnlyList<RepoSnapshot>> GetTopTrendingAsync(int count = 20, CancellationToken ct = default);
}
