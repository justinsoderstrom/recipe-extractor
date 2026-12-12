using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RecipeExtractor.Modules.Ingestion.Sources;
using RecipeExtractor.Modules.Notifications.Contracts;
using RecipeExtractor.Modules.Processing.Contracts;
using RecipeExtractor.Modules.Recipes.Contracts;
using Xunit;

namespace RecipeExtractor.Api.Tests;

/// <summary>
/// Drives jobs through the real background worker. Integrations that don't exist yet
/// (download, AI, PDF) are swapped for fakes at their module contracts.
/// </summary>
public sealed class PipelineTests
{
    private const string VideoUrl = "https://www.youtube.com/shorts/abcDEF12345";

    [Fact]
    public async Task Job_WithPendingIntegrations_FailsWithClearReason()
    {
        var notifier = new RecordingNotifier();
        await using var application = new ApiFactory(services => services.Replace(ServiceDescriptor.Singleton<INotifier>(notifier)));
        using var client = application.CreateClient();

        var job = await JobApi.WaitForFinishedAsync(client, (await JobApi.SubmitAsync(client, VideoUrl)).Id);

        Assert.Equal("Failed", job.Status);
        Assert.Equal("Downloading videos is not implemented yet.", job.Message);
        Assert.Equal("Recipe extraction failed", Assert.Single(notifier.Sent).Title);
    }

    [Fact]
    public async Task Job_WithRecipe_CompletesWithDocumentAndNotifies()
    {
        var notifier = new RecordingNotifier();
        var recipe = new Recipe("Garlic noodles", ["Noodles", "Garlic", "Butter"], ["Boil", "Toss"]);
        await using var application = new ApiFactory(services => UseFakes(services, notifier, [recipe]));
        using var client = application.CreateClient();

        var job = await JobApi.WaitForFinishedAsync(client, (await JobApi.SubmitAsync(client, VideoUrl)).Id);

        Assert.Equal("Completed", job.Status);
        Assert.Equal("garlic-noodles.pdf", job.DocumentPath);
        Assert.Equal("Recipe ready", Assert.Single(notifier.Sent).Title);
    }

    [Fact]
    public async Task Job_WithoutRecipe_EndsAsNoRecipeFound()
    {
        var notifier = new RecordingNotifier();
        await using var application = new ApiFactory(services => UseFakes(services, notifier, []));
        using var client = application.CreateClient();

        var job = await JobApi.WaitForFinishedAsync(client, (await JobApi.SubmitAsync(client, VideoUrl)).Id);

        Assert.Equal("NoRecipeFound", job.Status);
        Assert.Null(job.DocumentPath);
        Assert.Equal("No recipe found", Assert.Single(notifier.Sent).Title);
    }

    private static void UseFakes(IServiceCollection services, RecordingNotifier notifier, IReadOnlyList<Recipe> recipes)
    {
        services.Replace(ServiceDescriptor.Singleton<ISourceFetcher>(new FakeSourceFetcher()));
        services.Replace(ServiceDescriptor.Singleton<IRecipeExtractor>(new FakeRecipeExtractor(recipes)));
        services.Replace(ServiceDescriptor.Singleton<IRecipeDocumentWriter>(new FakeDocumentWriter()));
        services.Replace(ServiceDescriptor.Singleton<INotifier>(notifier));
    }

    private sealed class FakeSourceFetcher : ISourceFetcher
    {
        public Task<SourceMaterial> FetchAsync(Uri sourceUrl, CancellationToken cancellationToken) =>
            Task.FromResult(new SourceMaterial(sourceUrl, "Garlic noodles", "Ingredients: ...", null));
    }

    private sealed class FakeRecipeExtractor(IReadOnlyList<Recipe> recipes) : IRecipeExtractor
    {
        public Task<IReadOnlyList<Recipe>> ExtractAsync(SourceMaterial material, CancellationToken cancellationToken) =>
            Task.FromResult(recipes);
    }

    private sealed class FakeDocumentWriter : IRecipeDocumentWriter
    {
        public Task<RecipeDocument> WriteAsync(RecipeDocumentRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new RecipeDocument("garlic-noodles.pdf", "garlic-noodles.pdf"));
    }

    private sealed class RecordingNotifier : INotifier
    {
        public List<Notification> Sent { get; } = [];

        public Task NotifyAsync(Notification notification, CancellationToken cancellationToken)
        {
            lock (Sent)
            {
                Sent.Add(notification);
            }

            return Task.CompletedTask;
        }
    }
}
