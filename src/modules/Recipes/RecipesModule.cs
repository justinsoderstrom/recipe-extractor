using Microsoft.Extensions.DependencyInjection;
using RecipeExtractor.Modules.Recipes.Contracts;
using RecipeExtractor.Modules.Recipes.Documents;

namespace RecipeExtractor.Modules.Recipes;

/// <summary>Recipes module: the recipe model, PDF rendering, and storage of recipe documents.</summary>
public static class RecipesModule
{
    public static IServiceCollection AddRecipesModule(this IServiceCollection services)
    {
        services.AddSingleton<IRecipeDocumentWriter, PendingRecipeDocumentWriter>();
        return services;
    }
}
