using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TrendingRepos.Core.Interfaces;
using TrendingRepos.Core.Repositories;
using TrendingRepos.Core.Services;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((ctx, services) =>
    {
        var config = ctx.Configuration;

        services.AddSingleton<IGitHubDataService>(sp =>
            new GitHubDataService(
                config["GitHubPAT"]!,
                config["GitHubOrgOrUser"]!,
                sp.GetRequiredService<ILogger<GitHubDataService>>()));

        services.AddSingleton<TrendScorerService>();

        services.AddSingleton<IRepoRepository>(_ =>
            new PostgresRepoRepository(config["PostgresConnectionString"]!));
    })
    .Build();

await host.RunAsync();
