using RecipeExtractor.Modules.Ingestion;
using RecipeExtractor.Modules.Notifications;
using RecipeExtractor.Modules.Processing;
using RecipeExtractor.Modules.Recipes;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// The host only composes modules; each module registers its own services and endpoints.
builder.Services
    .AddIngestionModule(builder.Configuration)
    .AddProcessingModule()
    .AddRecipesModule()
    .AddNotificationsModule();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// In the container the built React app is copied to wwwroot and served by this same
// process, so the NAS runs one small service instead of a separate web server.
app.UseDefaultFiles();
app.MapStaticAssets();

app.MapHealthChecks("/api/health");
app.MapIngestionEndpoints();

// Any other path is a client-side route, so serve the React app; unknown /api
// routes still get a real 404 instead of HTML.
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program;
