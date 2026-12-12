using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace RecipeExtractor.Api.Tests;

public sealed class JobEndpointsTests
{
    [Fact]
    public async Task Submit_ValidYouTubeLink_ReturnsAcceptedWithQueuedJob()
    {
        await using var application = new ApiFactory();
        using var client = application.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/jobs", new { url = "https://youtube.com/shorts/abcDEF12345?si=share" }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var job = await response.Content.ReadFromJsonAsync<JobDto>(JobApi.Json, TestContext.Current.CancellationToken);
        Assert.NotNull(job);
        Assert.Equal($"/api/jobs/{job.Id}", response.Headers.Location?.ToString());
        Assert.Equal("https://www.youtube.com/shorts/abcDEF12345", job.SourceUrl);
        Assert.Equal("YouTube", job.Platform);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a link")]
    [InlineData("https://www.facebook.com/reel/123")]
    [InlineData("http://192.168.1.10/admin")]
    public async Task Submit_UnsupportedInput_ReturnsValidationProblem(string url)
    {
        await using var application = new ApiFactory();
        using var client = application.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/jobs", new { url }, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(TestContext.Current.CancellationToken);
        Assert.Contains("url", problem!.Errors.Keys);
    }

    [Fact]
    public async Task List_ReturnsNewestJobsFirst()
    {
        await using var application = new ApiFactory();
        using var client = application.CreateClient();
        var first = await JobApi.SubmitAsync(client, "https://youtu.be/aaaaaaaaaaa");
        var second = await JobApi.SubmitAsync(client, "https://youtu.be/bbbbbbbbbbb");

        var jobs = await client.GetFromJsonAsync<List<JobDto>>("/api/jobs", JobApi.Json, TestContext.Current.CancellationToken);

        Assert.Equal([second.Id, first.Id], jobs!.Select(j => j.Id));
    }

    [Fact]
    public async Task Get_UnknownJob_ReturnsNotFound()
    {
        await using var application = new ApiFactory();
        using var client = application.CreateClient();

        using var response = await client.GetAsync($"/api/jobs/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
