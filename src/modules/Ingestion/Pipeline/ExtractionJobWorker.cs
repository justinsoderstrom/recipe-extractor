using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RecipeExtractor.Modules.Ingestion.Jobs;
using RecipeExtractor.Modules.Ingestion.Persistence;

namespace RecipeExtractor.Modules.Ingestion.Pipeline;

/// <summary>
/// The background job runner: a hosted service that lives as long as the app and works
/// through queued jobs one at a time (one at a time keeps memory use low on the NAS).
/// </summary>
internal sealed partial class ExtractionJobWorker(
    IServiceScopeFactory scopeFactory,
    JobQueueSignal signal,
    TimeProvider clock,
    ILogger<ExtractionJobWorker> logger) : BackgroundService
{
    internal static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RequeueInterruptedJobsAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            bool processed;
            try
            {
                // A fresh scope (and DbContext) per job, like a web request gets per request.
                await using var scope = scopeFactory.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<ExtractionJobProcessor>();
                processed = await processor.ProcessNextAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
#pragma warning disable CA1031 // Keep the worker alive through transient errors such as a locked database.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                LogWorkerError(ex);
                processed = false;
            }

            if (!processed)
            {
                await signal.WaitAsync(PollInterval, stoppingToken);
            }
        }
    }

    private async Task RequeueInterruptedJobsAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IngestionDbContext>();
        var interrupted = await db.Jobs.Where(j => j.Status == ExtractionJobStatus.Running).ToListAsync(cancellationToken);
        foreach (var job in interrupted)
        {
            job.Requeue(clock.GetUtcNow());
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The extraction job worker hit an error and will retry")]
    private partial void LogWorkerError(Exception exception);
}
