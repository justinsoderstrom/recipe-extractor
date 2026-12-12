using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RecipeExtractor.Modules.Ingestion.Jobs;
using RecipeExtractor.Modules.Ingestion.Persistence;
using RecipeExtractor.Modules.Ingestion.Sources;
using RecipeExtractor.Modules.Notifications.Contracts;
using RecipeExtractor.Modules.Processing.Contracts;
using RecipeExtractor.Modules.Recipes.Contracts;

namespace RecipeExtractor.Modules.Ingestion.Pipeline;

/// <summary>
/// Runs one job through the pipeline: fetch source (NAS) -> extract recipes (Azure)
/// -> write PDF (NAS) -> notify. Other modules are reached only through their contracts.
/// </summary>
internal sealed partial class ExtractionJobProcessor(
    IngestionDbContext db,
    ISourceFetcher sourceFetcher,
    IRecipeExtractor recipeExtractor,
    IRecipeDocumentWriter documentWriter,
    INotifier notifier,
    TimeProvider clock,
    ILogger<ExtractionJobProcessor> logger)
{
    internal const string UnexpectedFailureMessage =
        "Something went wrong while processing this video. Check the server logs for details.";

    /// <returns><see langword="false"/> when there was no queued job to process.</returns>
    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken)
    {
        var job = await db.Jobs
            .Where(j => j.Status == ExtractionJobStatus.Queued)
            .OrderBy(j => j.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (job is null)
        {
            return false;
        }

        job.Start(clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        LogStarted(job.Id, job.SourceUrl);

        try
        {
            await RunPipelineAsync(job, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Shutting down. The job stays Running and is re-queued on next startup.
            throw;
        }
        catch (NotSupportedException ex)
        {
            // Expected, user-facing limitation (e.g. a pipeline step that doesn't exist yet).
            job.Fail(ex.Message, clock.GetUtcNow());
        }
#pragma warning disable CA1031 // A failed job must never crash the worker.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            LogFailed(ex, job.Id);
            job.Fail(UnexpectedFailureMessage, clock.GetUtcNow());
        }

        await db.SaveChangesAsync(cancellationToken);
        await NotifyAsync(job, cancellationToken);
        return true;
    }

    private async Task RunPipelineAsync(ExtractionJob job, CancellationToken cancellationToken)
    {
        var sourceUrl = new Uri(job.SourceUrl);
        var material = await sourceFetcher.FetchAsync(sourceUrl, cancellationToken);
        var recipes = await recipeExtractor.ExtractAsync(material, cancellationToken);

        if (recipes.Count == 0)
        {
            job.CompleteWithoutRecipe(clock.GetUtcNow());
            return;
        }

        var document = await documentWriter.WriteAsync(
            new RecipeDocumentRequest(sourceUrl, material.Title, recipes), cancellationToken);
        job.Complete(document.RelativePath, clock.GetUtcNow());
    }

    private async Task NotifyAsync(ExtractionJob job, CancellationToken cancellationToken)
    {
        var notification = job.Status switch
        {
            ExtractionJobStatus.Completed => new Notification("Recipe ready", $"Saved {job.DocumentPath}"),
            ExtractionJobStatus.NoRecipeFound => new Notification("No recipe found", job.SourceUrl),
            _ => new Notification("Recipe extraction failed", job.Message ?? job.SourceUrl),
        };

        try
        {
            await notifier.NotifyAsync(notification, cancellationToken);
        }
#pragma warning disable CA1031 // A failed notification must not undo a finished job.
        catch (Exception ex) when (ex is not OperationCanceledException)
#pragma warning restore CA1031
        {
            LogNotificationFailed(ex, job.Id);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Processing job {JobId} for {SourceUrl}")]
    private partial void LogStarted(Guid jobId, string sourceUrl);

    [LoggerMessage(Level = LogLevel.Error, Message = "Job {JobId} failed unexpectedly")]
    private partial void LogFailed(Exception exception, Guid jobId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not send the notification for job {JobId}")]
    private partial void LogNotificationFailed(Exception exception, Guid jobId);
}
