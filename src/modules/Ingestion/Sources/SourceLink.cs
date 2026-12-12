using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;

namespace RecipeExtractor.Modules.Ingestion.Sources;

internal enum SourcePlatform
{
    YouTube,
}

/// <summary>
/// A validated, normalized link to a supported source video. Parsing is strict on purpose:
/// the server only ever fetches HTTPS URLs on known hosts, which keeps user input from
/// pointing the NAS at arbitrary or internal addresses (SSRF).
/// </summary>
internal sealed partial record SourceLink(SourcePlatform Platform, string VideoId, Uri Url)
{
    private static readonly HashSet<string> YouTubeHosts =
        new(StringComparer.OrdinalIgnoreCase) { "youtube.com", "www.youtube.com", "m.youtube.com" };

    public static bool TryParse(
        string? input,
        [NotNullWhen(true)] out SourceLink? link,
        [NotNullWhen(false)] out string? error)
    {
        link = null;
        var candidate = ExtractUrl(input);
        if (candidate is null)
        {
            error = "Paste a link to a video.";
            return false;
        }

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            error = "That doesn't look like a web link.";
            return false;
        }

        var videoId = FindYouTubeVideoId(uri, out var isShort);
        if (videoId is null)
        {
            error = "Only YouTube video and Shorts links are supported right now.";
            return false;
        }

        var normalized = isShort
            ? new Uri($"https://www.youtube.com/shorts/{videoId}")
            : new Uri($"https://www.youtube.com/watch?v={videoId}");
        link = new SourceLink(SourcePlatform.YouTube, videoId, normalized);
        error = null;
        return true;
    }

    /// <summary>Phone share sheets often paste "Look at this! https://..."; take the first URL.</summary>
    private static string? ExtractUrl(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var trimmed = input.Trim();
        var match = EmbeddedUrl().Match(trimmed);
        if (match.Success)
        {
            return match.Value;
        }

        return trimmed.Contains(' ', StringComparison.Ordinal) ? null : "https://" + trimmed;
    }

    private static string? FindYouTubeVideoId(Uri uri, out bool isShort)
    {
        isShort = false;
        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        string? id = null;

        if (uri.Host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase) && segments.Length == 1)
        {
            id = segments[0];
        }
        else if (YouTubeHosts.Contains(uri.Host))
        {
            if (segments is ["shorts", var shortId])
            {
                id = shortId;
                isShort = true;
            }
            else if (segments is ["watch"])
            {
                id = QueryHelpers.ParseQuery(uri.Query).TryGetValue("v", out var v) ? v.ToString() : null;
            }
        }

        return id is not null && VideoIdPattern().IsMatch(id) ? id : null;
    }

    [GeneratedRegex(@"https?://\S+", RegexOptions.IgnoreCase)]
    private static partial Regex EmbeddedUrl();

    [GeneratedRegex("^[A-Za-z0-9_-]{11}$")]
    private static partial Regex VideoIdPattern();
}
