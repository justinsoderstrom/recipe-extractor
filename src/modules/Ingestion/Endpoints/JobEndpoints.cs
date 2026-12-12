using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using RecipeExtractor.Modules.Ingestion.Jobs;
using RecipeExtractor.Modules.Ingestion.Persistence;
using RecipeExtractor.Modules.Ingestion.Pipeline;
using RecipeExtractor.Modules.Ingestion.Sources;

namespace RecipeExtractor.Modules.Ingestion.Endpoints;

internal sealed record SubmitJobRequest(string? Url);

internal sealed record JobResponse(
    Guid Id,
    string SourceUrl,
    string Platform,
    ExtractionJobStatus Status,
    string? Message,
    string? DocumentPath,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static JobResponse From(ExtractionJob job) => new(
        job.Id, job.SourceUrl, job.Platform, job.Status, job.Message, job.DocumentPath, job.CreatedAt, job.UpdatedAt);
}

internal static class JobEndpoints
{
    private const int RecentJobLimit = 20;

    public static void Map(IEndpointRouteBuilder endpoints)
    {
        var jobs = endpoints.MapGroup("/api/jobs").WithTags("Jobs");
        jobs.MapPost("/", SubmitAsync).WithName("SubmitJob");
        jobs.MapGet("/", ListRecentAsync).WithName("ListJobs");
        jobs.MapGet("/{id:guid}", GetAsync).WithName("GetJob");
    }

    // 202 Accepted (not 201 Created) says "I've taken this on, it isn't done yet".
    private static async Task<Results<Accepted<JobResponse>, ValidationProblem>> SubmitAsync(
        SubmitJobRequest request,
        IngestionDbContext db,
        JobQueueSignal signal,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (!SourceLink.TryParse(request.Url, out var link, out var error))
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["url"] = [error] });
        }

        var job = ExtractionJob.Create(link.Url, link.Platform.ToString(), clock.GetUtcNow());
        db.Jobs.Add(job);
        await db.SaveChangesAsync(cancellationToken);
        signal.Notify();

        return TypedResults.Accepted($"/api/jobs/{job.Id}", JobResponse.From(job));
    }

    private static async Task<Ok<List<JobResponse>>> ListRecentAsync(IngestionDbContext db, CancellationToken cancellationToken)
    {
        var jobs = await db.Jobs.AsNoTracking()
            .OrderByDescending(j => j.CreatedAt)
            .Take(RecentJobLimit)
            .ToListAsync(cancellationToken);
        return TypedResults.Ok(jobs.ConvertAll(JobResponse.From));
    }

    private static async Task<Results<Ok<JobResponse>, NotFound>> GetAsync(
        Guid id, IngestionDbContext db, CancellationToken cancellationToken)
    {
        var job = await db.Jobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == id, cancellationToken);
        return job is null ? TypedResults.NotFound() : TypedResults.Ok(JobResponse.From(job));
    }
}
