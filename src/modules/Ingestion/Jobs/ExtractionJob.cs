using System.Text.Json.Serialization;

namespace RecipeExtractor.Modules.Ingestion.Jobs;

[JsonConverter(typeof(JsonStringEnumConverter<ExtractionJobStatus>))]
internal enum ExtractionJobStatus
{
    Queued,
    Running,
    Completed,
    NoRecipeFound,
    Failed,
}

/// <summary>
/// One attempt to turn a source video into a recipe document. State changes go through
/// methods so the rules (what can follow what) live in one place.
/// </summary>
internal sealed class ExtractionJob
{
    private ExtractionJob()
    {
    }

    public Guid Id { get; private set; }
    public string SourceUrl { get; private set; } = "";
    public string Platform { get; private set; } = "";
    public ExtractionJobStatus Status { get; private set; }
    public string? Message { get; private set; }
    public string? DocumentPath { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static ExtractionJob Create(Uri sourceUrl, string platform, DateTimeOffset now) => new()
    {
        // Version 7 GUIDs are time-ordered, which keeps the primary key index tidy.
        Id = Guid.CreateVersion7(now),
        SourceUrl = sourceUrl.ToString(),
        Platform = platform,
        Status = ExtractionJobStatus.Queued,
        CreatedAt = now,
        UpdatedAt = now,
    };

    public void Start(DateTimeOffset now) => Transition(ExtractionJobStatus.Running, null, now, ExtractionJobStatus.Queued);

    public void Complete(string documentPath, DateTimeOffset now)
    {
        Transition(ExtractionJobStatus.Completed, null, now, ExtractionJobStatus.Running);
        DocumentPath = documentPath;
    }

    public void CompleteWithoutRecipe(DateTimeOffset now) =>
        Transition(ExtractionJobStatus.NoRecipeFound, "No recipe was found in this video.", now, ExtractionJobStatus.Running);

    public void Fail(string reason, DateTimeOffset now) => Transition(ExtractionJobStatus.Failed, reason, now, ExtractionJobStatus.Running);

    /// <summary>Puts a job interrupted by a shutdown back in the queue.</summary>
    public void Requeue(DateTimeOffset now) => Transition(ExtractionJobStatus.Queued, null, now, ExtractionJobStatus.Running);

    private void Transition(ExtractionJobStatus to, string? message, DateTimeOffset now, ExtractionJobStatus requiredFrom)
    {
        if (Status != requiredFrom)
        {
            throw new InvalidOperationException($"Cannot move job {Id} from {Status} to {to}.");
        }

        Status = to;
        Message = message;
        UpdatedAt = now;
    }
}
