using System.Text.Json.Serialization;

namespace TrendingRepos.Core.Models;

public class RepoSnapshot
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = default!;

    [JsonPropertyName("repoFullName")]
    public string RepoFullName { get; set; } = default!;

    [JsonPropertyName("stars")]
    public int Stars { get; set; }

    [JsonPropertyName("forks")]
    public int Forks { get; set; }

    [JsonPropertyName("openPRs")]
    public int OpenPRs { get; set; }

    [JsonPropertyName("commitCount24h")]
    public int CommitCount24h { get; set; }

    [JsonPropertyName("trendScore")]
    public double TrendScore { get; set; }

    [JsonPropertyName("capturedAt")]
    public DateTimeOffset CapturedAt { get; set; }
}
