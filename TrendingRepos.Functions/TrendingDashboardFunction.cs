using System.Net;
using System.Text;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using TrendingRepos.Core.Interfaces;
using TrendingRepos.Core.Models;

namespace TrendingRepos.Functions;

public sealed class TrendingDashboardFunction
{
    private readonly IRepoRepository _repository;
    private readonly ILogger<TrendingDashboardFunction> _logger;

    public TrendingDashboardFunction(IRepoRepository repository, ILogger<TrendingDashboardFunction> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    [Function(nameof(TrendingDashboardFunction))]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "trending")] HttpRequestData req,
        FunctionContext context)
    {
        var repos = await _repository.GetTopTrendingAsync(50, context.CancellationToken);

        var response = req.CreateResponse(HttpStatusCode.OK);
        response.Headers.Add("Content-Type", "text/html; charset=utf-8");
        await response.WriteStringAsync(BuildHtml(repos));
        return response;
    }

    private static string BuildHtml(IReadOnlyList<RepoSnapshot> repos)
    {
        var sb = new StringBuilder();
        sb.Append("""
            <!DOCTYPE html>
            <html lang="en">
            <head>
              <meta charset="UTF-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1.0" />
              <meta http-equiv="refresh" content="60" />
              <title>Trending Repos</title>
              <style>
                *, *::before, *::after { box-sizing: border-box; margin: 0; padding: 0; }
                body {
                  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif;
                  background: #0d1117; color: #e6edf3; min-height: 100vh; padding: 2rem;
                }
                h1 { font-size: 1.6rem; font-weight: 700; margin-bottom: 0.25rem; }
                .subtitle { color: #8b949e; font-size: 0.85rem; margin-bottom: 2rem; }
                .grid {
                  display: grid;
                  grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
                  gap: 1rem;
                }
                .card {
                  background: #161b22; border: 1px solid #30363d;
                  border-radius: 10px; padding: 1.2rem;
                  transition: border-color .2s;
                }
                .card:hover { border-color: #58a6ff; }
                .card-header { display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 1rem; }
                .repo-name { font-weight: 600; font-size: 0.95rem; color: #58a6ff; word-break: break-all; }
                .rank { font-size: 0.75rem; color: #8b949e; background: #21262d; padding: 2px 8px; border-radius: 20px; white-space: nowrap; }
                .score-bar-wrap { background: #21262d; border-radius: 4px; height: 6px; margin-bottom: 1rem; overflow: hidden; }
                .score-bar { height: 100%; border-radius: 4px; background: linear-gradient(90deg, #238636, #3fb950); }
                .stats { display: grid; grid-template-columns: 1fr 1fr; gap: 0.5rem; }
                .stat { background: #21262d; border-radius: 6px; padding: 0.5rem 0.75rem; }
                .stat-label { font-size: 0.7rem; color: #8b949e; text-transform: uppercase; letter-spacing: .05em; }
                .stat-value { font-size: 1rem; font-weight: 600; margin-top: 1px; }
                .score-value { color: #3fb950; }
                .stars-value { color: #e3b341; }
                .empty { text-align: center; color: #8b949e; margin-top: 4rem; }
                .empty h2 { font-size: 1.2rem; margin-bottom: 0.5rem; }
                footer { margin-top: 2rem; text-align: center; font-size: 0.75rem; color: #8b949e; }
              </style>
            </head>
            <body>
              <h1>&#128293; Trending Repos</h1>
            """);

        if (repos.Count == 0)
        {
            sb.Append("""
              <p class="subtitle">Auto-refreshes every 60 seconds</p>
              <div class="empty">
                <h2>No data yet</h2>
                <p>Trigger GitHubPollerFunction to populate the dashboard.</p>
              </div>
            """);
        }
        else
        {
            var maxScore = repos.Max(r => r.TrendScore);
            sb.Append($"""<p class="subtitle">{repos.Count} repos tracked &nbsp;·&nbsp; last updated {repos.Max(r => r.CapturedAt):HH:mm:ss UTC} &nbsp;·&nbsp; auto-refreshes every 60 s</p>""");
            sb.Append("""<div class="grid">""");

            for (int i = 0; i < repos.Count; i++)
            {
                var r = repos[i];
                var barWidth = maxScore > 0 ? (int)Math.Round(r.TrendScore / maxScore * 100) : 0;
                var shortName = r.RepoFullName.Contains('/') ? r.RepoFullName.Split('/')[1] : r.RepoFullName;

                sb.Append($"""
                  <div class="card">
                    <div class="card-header">
                      <span class="repo-name" title="{r.RepoFullName}">{shortName}</span>
                      <span class="rank">#{i + 1}</span>
                    </div>
                    <div class="score-bar-wrap"><div class="score-bar" style="width:{barWidth}%"></div></div>
                    <div class="stats">
                      <div class="stat">
                        <div class="stat-label">Trend Score</div>
                        <div class="stat-value score-value">{r.TrendScore:F1}</div>
                      </div>
                      <div class="stat">
                        <div class="stat-label">Stars</div>
                        <div class="stat-value stars-value">{r.Stars:N0}</div>
                      </div>
                      <div class="stat">
                        <div class="stat-label">Forks</div>
                        <div class="stat-value">{r.Forks:N0}</div>
                      </div>
                      <div class="stat">
                        <div class="stat-label">Commits (24h)</div>
                        <div class="stat-value">{r.CommitCount24h}</div>
                      </div>
                      <div class="stat">
                        <div class="stat-label">Open PRs</div>
                        <div class="stat-value">{r.OpenPRs}</div>
                      </div>
                      <div class="stat">
                        <div class="stat-label">Captured</div>
                        <div class="stat-value" style="font-size:.8rem">{r.CapturedAt:HH:mm}</div>
                      </div>
                    </div>
                  </div>
                """);
            }

            sb.Append("</div>");
        }

        sb.Append("""
              <footer>TrendingRepos &nbsp;·&nbsp; .NET 8 Azure Functions v4</footer>
            </body>
            </html>
            """);

        return sb.ToString();
    }
}
