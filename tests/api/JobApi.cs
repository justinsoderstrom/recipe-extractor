using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit;

namespace RecipeExtractor.Api.Tests;

/// <summary>The job resource as a client sees it over HTTP.</summary>
internal sealed record JobDto(
    Guid Id,
    string SourceUrl,
    string Platform,
    string Status,
    string? Message,
    string? DocumentPath,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

internal static class JobApi
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static async Task<JobDto> SubmitAsync(HttpClient client, string url)
    {
        using var response = await client.PostAsJsonAsync("/api/jobs", new { url }, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JobDto>(Json, TestContext.Current.CancellationToken))!;
    }

    /// <summary>Polls until the background worker has finished the job.</summary>
    public static async Task<JobDto> WaitForFinishedAsync(HttpClient client, Guid id)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (true)
        {
            var job = await client.GetFromJsonAsync<JobDto>($"/api/jobs/{id}", Json, TestContext.Current.CancellationToken);
            if (job!.Status is not ("Queued" or "Running"))
            {
                return job;
            }

            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException($"Job {id} is still {job.Status}.");
            }

            await Task.Delay(50, TestContext.Current.CancellationToken);
        }
    }
}
