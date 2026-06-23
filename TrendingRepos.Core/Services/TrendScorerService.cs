using TrendingRepos.Core.Models;

namespace TrendingRepos.Core.Services;

public sealed class TrendScorerService
{
    // Weighted delta: Δstars×2 + Δforks×1.5 + Δcommits×3 + openPRs×1
    public double ComputeScore(RepoSnapshot current, RepoSnapshot? previous)
    {
        if (previous is null)
            return current.Stars * 2.0 + current.Forks * 1.5 + current.CommitCount24h * 3.0 + current.OpenPRs;

        double deltaStars = current.Stars - previous.Stars;
        double deltaForks = current.Forks - previous.Forks;
        double deltaCommits = current.CommitCount24h - previous.CommitCount24h;

        return deltaStars * 2.0 + deltaForks * 1.5 + deltaCommits * 3.0 + current.OpenPRs;
    }
}
