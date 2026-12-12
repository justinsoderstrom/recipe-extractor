using RecipeExtractor.Modules.Ingestion.Sources;
using Xunit;

namespace RecipeExtractor.Api.Tests;

public sealed class SourceLinkTests
{
    [Theory]
    [InlineData("https://www.youtube.com/shorts/abcDEF12345", "https://www.youtube.com/shorts/abcDEF12345")]
    [InlineData("https://youtube.com/shorts/abcDEF12345?si=xyz", "https://www.youtube.com/shorts/abcDEF12345")]
    [InlineData("youtube.com/shorts/abcDEF12345", "https://www.youtube.com/shorts/abcDEF12345")]
    [InlineData("https://m.youtube.com/watch?v=abcDEF12345&t=10", "https://www.youtube.com/watch?v=abcDEF12345")]
    [InlineData("https://youtu.be/abcDEF12345", "https://www.youtube.com/watch?v=abcDEF12345")]
    [InlineData("Try this! https://youtube.com/shorts/abcDEF12345 so good", "https://www.youtube.com/shorts/abcDEF12345")]
    public void TryParse_SupportedYouTubeLinks_Normalizes(string input, string expected)
    {
        Assert.True(SourceLink.TryParse(input, out var link, out _));
        Assert.Equal(expected, link.Url.ToString());
        Assert.Equal(SourcePlatform.YouTube, link.Platform);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("ftp://youtube.com/shorts/abcDEF12345")]
    [InlineData("https://youtube.com.evil.example/shorts/abcDEF12345")]
    [InlineData("https://www.youtube.com/shorts/too-short")]
    [InlineData("https://www.youtube.com/@somechannel")]
    [InlineData("https://www.facebook.com/reel/1234567890")]
    public void TryParse_UnsupportedInput_ReturnsError(string? input)
    {
        Assert.False(SourceLink.TryParse(input, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }
}
