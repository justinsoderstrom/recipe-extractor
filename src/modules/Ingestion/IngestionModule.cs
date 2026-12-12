using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RecipeExtractor.Modules.Ingestion.Endpoints;
using RecipeExtractor.Modules.Ingestion.Persistence;
using RecipeExtractor.Modules.Ingestion.Pipeline;
using RecipeExtractor.Modules.Ingestion.Sources;

namespace RecipeExtractor.Modules.Ingestion;

/// <summary>
/// Ingestion module: accepts video links, tracks extraction jobs, runs the background
/// pipeline, and fetches source media. This class is the module's only public entry point.
/// </summary>
public static class IngestionModule
{
    public const string ConnectionStringName = "RecipeExtractor";

    public static IServiceCollection AddIngestionModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<IngestionDbContext>(options => options.UseSqlite(connectionString));
        services.AddSingleton<JobQueueSignal>();
        services.AddScoped<ExtractionJobProcessor>();
        services.AddSingleton<ISourceFetcher, PendingSourceFetcher>();
        services.TryAddSingleton(TimeProvider.System);

        // Hosted services start in registration order: migrate before the worker runs.
        services.AddHostedService<DatabaseMigrator>();
        services.AddHostedService<ExtractionJobWorker>();
        return services;
    }

    public static IEndpointRouteBuilder MapIngestionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        JobEndpoints.Map(endpoints);
        return endpoints;
    }
}
