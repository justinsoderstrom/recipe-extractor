using RecipeExtractor.Modules.Processing.Contracts;
using RecipeExtractor.Modules.Recipes.Contracts;

namespace RecipeExtractor.Modules.Processing.Extraction;

/// <summary>Placeholder until the Microsoft Foundry integration lands.</summary>
internal sealed class PendingRecipeExtractor : IRecipeExtractor
{
    public Task<IReadOnlyList<Recipe>> ExtractAsync(SourceMaterial material, CancellationToken cancellationToken) =>
        throw new NotSupportedException("AI recipe extraction is not implemented yet.");
}
