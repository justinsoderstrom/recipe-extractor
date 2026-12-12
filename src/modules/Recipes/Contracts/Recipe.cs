namespace RecipeExtractor.Modules.Recipes.Contracts;

/// <summary>A recipe identified in source content. A source may contain zero or many.</summary>
public sealed record Recipe(
    string Title,
    IReadOnlyList<string> Ingredients,
    IReadOnlyList<string> Steps,
    string? Notes = null);
