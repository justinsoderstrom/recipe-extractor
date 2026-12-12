namespace RecipeExtractor.Modules.Recipes.Contracts;

/// <summary>Renders recipes as a PDF recipe document and stores it (on the NAS share).</summary>
public interface IRecipeDocumentWriter
{
    Task<RecipeDocument> WriteAsync(RecipeDocumentRequest request, CancellationToken cancellationToken);
}

/// <param name="SourceUrl">Where the recipes came from, printed in the document for provenance.</param>
/// <param name="SourceTitle">The source video's title, if known. Used for the file name.</param>
public sealed record RecipeDocumentRequest(Uri SourceUrl, string? SourceTitle, IReadOnlyList<Recipe> Recipes);

/// <param name="FileName">The PDF's file name, e.g. <c>garlic-butter-noodles.pdf</c>.</param>
/// <param name="RelativePath">Path relative to the configured recipe output folder.</param>
public sealed record RecipeDocument(string FileName, string RelativePath);
