namespace TrendingRepos.Core.Models;

public class RepoSnapshotEvent
{
    public string EventId { get; init; } = Guid.NewGuid().ToString();
    public string RepoFullName { get; set; } = default!;
    public RepoSnapshot Snapshot { get; set; } = default!;
    public DateTimeOffset EnqueuedAt { get; init; } = DateTimeOffset.UtcNow;
}
