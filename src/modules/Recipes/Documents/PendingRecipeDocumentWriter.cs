using RecipeExtractor.Modules.Recipes.Contracts;

namespace RecipeExtractor.Modules.Recipes.Documents;

/// <summary>Placeholder until PDF rendering lands in the YouTube pipeline milestone.</summary>
internal sealed class PendingRecipeDocumentWriter : IRecipeDocumentWriter
{
    public Task<RecipeDocument> WriteAsync(RecipeDocumentRequest request, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Saving recipe PDFs is not implemented yet.");
}
