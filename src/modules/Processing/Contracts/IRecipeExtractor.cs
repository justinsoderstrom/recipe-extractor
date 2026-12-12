using RecipeExtractor.Modules.Recipes.Contracts;

namespace RecipeExtractor.Modules.Processing.Contracts;

/// <summary>
/// Finds recipes in source material using AI (Microsoft Foundry). Implementations must not
/// invent recipes: a video without one returns an empty list.
/// </summary>
public interface IRecipeExtractor
{
    Task<IReadOnlyList<Recipe>> ExtractAsync(SourceMaterial material, CancellationToken cancellationToken);
}

/// <summary>Everything gathered from a source video that may contain the recipe.</summary>
/// <param name="Caption">The post's description/caption text.</param>
/// <param name="MediaFilePath">Local path of the downloaded media (for transcription and on-screen text).</param>
public sealed record SourceMaterial(Uri SourceUrl, string? Title, string? Caption, string? MediaFilePath);
