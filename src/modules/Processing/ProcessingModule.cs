using Microsoft.Extensions.DependencyInjection;
using RecipeExtractor.Modules.Processing.Contracts;
using RecipeExtractor.Modules.Processing.Extraction;

namespace RecipeExtractor.Modules.Processing;

/// <summary>Processing module: AI work (transcription, on-screen text, recipe extraction) on Azure.</summary>
public static class ProcessingModule
{
    public static IServiceCollection AddProcessingModule(this IServiceCollection services)
    {
        services.AddSingleton<IRecipeExtractor, PendingRecipeExtractor>();
        return services;
    }
}
