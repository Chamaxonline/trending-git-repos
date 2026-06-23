using Dapper;
using Npgsql;
using TrendingRepos.Core.Interfaces;
using TrendingRepos.Core.Models;

namespace TrendingRepos.Core.Repositories;

public sealed class PostgresRepoRepository : IRepoRepository
{
    private readonly string _connectionString;

    public PostgresRepoRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<RepoSnapshot?> GetLatestAsync(string repoFullName, CancellationToken ct = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        return await conn.QueryFirstOrDefaultAsync<RepoSnapshot>(
            """
            SELECT  id                AS "Id",
                    repo_full_name    AS "RepoFullName",
                    stars             AS "Stars",
                    forks             AS "Forks",
                    open_prs          AS "OpenPRs",
                    commit_count_24h  AS "CommitCount24h",
                    trend_score       AS "TrendScore",
                    captured_at       AS "CapturedAt"
            FROM    repo_snapshots
            WHERE   repo_full_name = @RepoFullName
            ORDER   BY captured_at DESC
            LIMIT   1
            """,
            new { RepoFullName = repoFullName });
    }

    public async Task<IReadOnlyList<RepoSnapshot>> GetTopTrendingAsync(int count = 20, CancellationToken ct = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        var rows = await conn.QueryAsync<RepoSnapshot>(
            """
            SELECT  id                AS "Id",
                    repo_full_name    AS "RepoFullName",
                    stars             AS "Stars",
                    forks             AS "Forks",
                    open_prs          AS "OpenPRs",
                    commit_count_24h  AS "CommitCount24h",
                    trend_score       AS "TrendScore",
                    captured_at       AS "CapturedAt"
            FROM (
                SELECT DISTINCT ON (repo_full_name) *
                FROM   repo_snapshots
                ORDER  BY repo_full_name, captured_at DESC
            ) latest
            ORDER  BY trend_score DESC
            LIMIT  @Count
            """,
            new { Count = count });
        return rows.ToList();
    }

    public async Task UpsertAsync(RepoSnapshot snapshot, CancellationToken ct = default)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.ExecuteAsync(
            """
            INSERT INTO repo_snapshots
                (id, repo_full_name, stars, forks, open_prs, commit_count_24h, trend_score, captured_at)
            VALUES
                (@Id, @RepoFullName, @Stars, @Forks, @OpenPRs, @CommitCount24h, @TrendScore, @CapturedAt)
            ON CONFLICT (id) DO UPDATE SET
                stars            = EXCLUDED.stars,
                forks            = EXCLUDED.forks,
                open_prs         = EXCLUDED.open_prs,
                commit_count_24h = EXCLUDED.commit_count_24h,
                trend_score      = EXCLUDED.trend_score,
                captured_at      = EXCLUDED.captured_at
            """,
            new
            {
                snapshot.Id,
                snapshot.RepoFullName,
                snapshot.Stars,
                snapshot.Forks,
                snapshot.OpenPRs,
                snapshot.CommitCount24h,
                snapshot.TrendScore,
                snapshot.CapturedAt
            });
    }
}
