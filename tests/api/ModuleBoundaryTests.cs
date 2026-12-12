using System.Reflection;
using RecipeExtractor.Modules.Ingestion;
using RecipeExtractor.Modules.Notifications;
using RecipeExtractor.Modules.Processing;
using RecipeExtractor.Modules.Recipes;
using Xunit;

namespace RecipeExtractor.Api.Tests;

/// <summary>
/// Architecture tests: the compiler enforces "internal", these tests enforce the rules
/// that keep the modular monolith modular as it grows.
/// </summary>
public sealed class ModuleBoundaryTests
{
    public static TheoryData<string> Modules => new(ModuleAssemblies.Keys);

    private static readonly Dictionary<string, Assembly> ModuleAssemblies = new()
    {
        ["Ingestion"] = typeof(IngestionModule).Assembly,
        ["Processing"] = typeof(ProcessingModule).Assembly,
        ["Recipes"] = typeof(RecipesModule).Assembly,
        ["Notifications"] = typeof(NotificationsModule).Assembly,
    };

    /// <summary>Allowed module-to-module references. Ingestion orchestrates the pipeline.</summary>
    private static readonly Dictionary<string, string[]> AllowedDependencies = new()
    {
        ["Ingestion"] = ["Processing", "Recipes", "Notifications"],
        ["Processing"] = ["Recipes"],
        ["Recipes"] = [],
        ["Notifications"] = [],
    };

    [Theory]
    [MemberData(nameof(Modules))]
    public void Module_ExposesOnlyContractsAndItsRegistrationClass(string module)
    {
        var assembly = ModuleAssemblies[module];
        var contractsNamespace = $"RecipeExtractor.Modules.{module}.Contracts";

        var leaked = assembly.GetExportedTypes()
            .Where(t => t.Namespace != contractsNamespace && t.Name != $"{module}Module")
            .Select(t => t.FullName)
            .ToList();

        Assert.Empty(leaked);
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Module_ReferencesOnlyAllowedModules(string module)
    {
        var referenced = ModuleAssemblies[module].GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => name.StartsWith("RecipeExtractor.", StringComparison.Ordinal))
            .Select(name => name.Replace("RecipeExtractor.Modules.", "", StringComparison.Ordinal))
            .ToList();

        Assert.All(referenced, name => Assert.Contains(name, AllowedDependencies[module]));
    }
}
