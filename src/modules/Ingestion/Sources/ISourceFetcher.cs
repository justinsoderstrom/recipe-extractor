using RecipeExtractor.Modules.Processing.Contracts;

namespace RecipeExtractor.Modules.Ingestion.Sources;

/// <summary>Downloads a source video and its metadata (yt-dlp, on the NAS).</summary>
internal interface ISourceFetcher
{
    Task<SourceMaterial> FetchAsync(Uri sourceUrl, CancellationToken cancellationToken);
}

/// <summary>Placeholder until yt-dlp integration lands in the YouTube pipeline milestone.</summary>
internal sealed class PendingSourceFetcher : ISourceFetcher
{
    public Task<SourceMaterial> FetchAsync(Uri sourceUrl, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Downloading videos is not implemented yet.");
}
