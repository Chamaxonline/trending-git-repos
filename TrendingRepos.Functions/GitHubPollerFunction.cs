using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using TrendingRepos.Core.Interfaces;
using TrendingRepos.Core.Services;

namespace TrendingRepos.Functions;

public sealed class GitHubPollerFunction
{
    private readonly IGitHubDataService _gitHub;
    private readonly IRepoRepository _repository;
    private readonly TrendScorerService _scorer;
    private readonly ILogger<GitHubPollerFunction> _logger;

    public GitHubPollerFunction(
        IGitHubDataService gitHub,
        IRepoRepository repository,
        TrendScorerService scorer,
        ILogger<GitHubPollerFunction> logger)
    {
        _gitHub = gitHub;
        _repository = repository;
        _scorer = scorer;
        _logger = logger;
    }

    [Function(nameof(GitHubPollerFunction))]
    public async Task Run(
        [TimerTrigger("0 */30 * * * *")] TimerInfo timer,
        FunctionContext context)
    {
        _logger.LogInformation("GitHub poller fired at {Time}", DateTimeOffset.UtcNow);

        var snapshots = await _gitHub.GetRepoSnapshotsAsync(context.CancellationToken);

        foreach (var snapshot in snapshots)
        {
            var previous = await _repository.GetLatestAsync(snapshot.RepoFullName, context.CancellationToken);
            snapshot.TrendScore = _scorer.ComputeScore(snapshot, previous);
            await _repository.UpsertAsync(snapshot, context.CancellationToken);

            _logger.LogInformation("Scored {Repo}: {Score:F2}", snapshot.RepoFullName, snapshot.TrendScore);
        }

        _logger.LogInformation("Processed {Count} repo(s)", snapshots.Count);
    }
}
