using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace MusicSync.Core;

/// <summary>
/// Stable identifiers for YouTube-only tracks, which have no MusicBrainz recording ID.
/// </summary>
public static class YouTubeIds
{
    public static bool TryGetVideoId(string url, out string videoId)
    {
        videoId = string.Empty;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            return false;

        var host = uri.Host.ToLowerInvariant();
        var query = ParseQuery(uri.Query);
        if (query.ContainsKey("list"))
            return false;

        if (host is "youtube.com" or "www.youtube.com" or "m.youtube.com")
        {
            if (uri.AbsolutePath != "/watch" || !query.TryGetValue("v", out var value))
                return false;
            videoId = value;
        }
        else if (host == "youtu.be")
        {
            videoId = uri.AbsolutePath.Trim('/').Split('/')[0];
            if (query.ContainsKey("v")) return false;
        }
        else return false;

        return Regex.IsMatch(videoId, "^[A-Za-z0-9_-]{11}$", RegexOptions.CultureInvariant);
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pieces = part.Split('=', 2);
            var key = Uri.UnescapeDataString(pieces[0]);
            if (!result.ContainsKey(key))
                result[key] = pieces.Length > 1 ? Uri.UnescapeDataString(pieces[1]) : string.Empty;
        }
        return result;
    }

    public static Guid RecordingIdFor(string videoId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("musicsync:youtube:" + videoId));
        return new Guid(hash.AsSpan(0, 16));
    }
}
