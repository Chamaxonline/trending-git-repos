using Microsoft.Extensions.Logging;
using Octokit;
using TrendingRepos.Core.Interfaces;
using TrendingRepos.Core.Models;

namespace TrendingRepos.Core.Services;

public sealed class GitHubDataService : IGitHubDataService
{
    private readonly GitHubClient _client;
    private readonly string _orgOrUser;
    private readonly ILogger<GitHubDataService> _logger;

    public GitHubDataService(string pat, string orgOrUser, ILogger<GitHubDataService> logger)
    {
        _client = new GitHubClient(new ProductHeaderValue("TrendingReposTracker"))
        {
            Credentials = new Credentials(pat)
        };
        _orgOrUser = orgOrUser;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Models.RepoSnapshot>> GetRepoSnapshotsAsync(CancellationToken ct = default)
    {
        var repos = await _client.Repository.GetAllForUser(_orgOrUser);
        var snapshots = new List<Models.RepoSnapshot>(repos.Count);
        var since = DateTimeOffset.UtcNow.AddHours(-24);

        foreach (var repo in repos)
        {
            int commitCount = 0;
            int openPRs = 0;

            try
            {
                var commits = await _client.Repository.Commit.GetAll(
                    repo.Owner.Login, repo.Name,
                    new CommitRequest { Since = since });
                commitCount = commits.Count;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not fetch commits for {Repo}", repo.FullName);
            }

            try
            {
                var prs = await _client.PullRequest.GetAllForRepository(
                    repo.Owner.Login, repo.Name,
                    new PullRequestRequest { State = ItemStateFilter.Open });
                openPRs = prs.Count;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not fetch PRs for {Repo}", repo.FullName);
            }

            snapshots.Add(new Models.RepoSnapshot
            {
                Id = $"{repo.FullName.Replace('/', '_')}:{DateTimeOffset.UtcNow:yyyyMMddHHmm}",
                RepoFullName = repo.FullName,
                Stars = repo.StargazersCount,
                Forks = repo.ForksCount,
                OpenPRs = openPRs,
                CommitCount24h = commitCount,
                CapturedAt = DateTimeOffset.UtcNow
            });
        }

        _logger.LogInformation("Fetched {Count} repo snapshots for {OrgOrUser}", snapshots.Count, _orgOrUser);
        return snapshots;
    }
}
