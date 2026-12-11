using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace GestureSign.WinUI;

internal sealed record ComponentRelease(Version Version, Uri Package, long Bytes, string? Sha256);

internal static class ComponentReleaseCatalog
{
    private const string ReleasesApi = "https://api.github.com/repos/Tomclanc/GestureSignv2/releases";
    private const string ReleaseSite = "https://github.com/Tomclanc/GestureSignv2/releases";
    internal const string DownloadRoot = ReleaseSite + "/download/";

    public static async Task<ComponentRelease?> FindAsync(HttpClient client, string prefix, Version minimum,
        Func<Version, string> packageName, bool requireDigest, CancellationToken token)
    {
        ComponentRelease? best = null;
        for (var page = 1; ; page++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{ReleasesApi}?per_page=100&page={page}");
            request.Headers.UserAgent.ParseAdd("GestureSign-ComponentUpdater");
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
                return await FindOnWebsiteAsync(client, prefix, minimum, packageName, requireDigest, token);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(token);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: token);
            var candidate = Select(json.RootElement, prefix, minimum, packageName, requireDigest);
            if (candidate is not null && (best is null || candidate.Version > best.Version)) best = candidate;
            if (!response.Headers.TryGetValues("Link", out var links) ||
                !links.Any(link => link.Contains("rel=\"next\"", StringComparison.Ordinal))) return best;
        }
    }

    private static async Task<ComponentRelease?> FindOnWebsiteAsync(HttpClient client, string prefix,
        Version minimum, Func<Version, string> packageName, bool requireDigest, CancellationToken token)
    {
        const string releasePath = "/Tomclanc/GestureSignv2/releases";
        var versions = new HashSet<Version>();
        for (var page = 1; ; page++)
        {
            var html = await client.GetStringAsync($"{ReleaseSite}?page={page}", token);
            foreach (Match match in Regex.Matches(html, "href=\"/Tomclanc/GestureSignv2/releases/tag/([^\"]+)\"",
                RegexOptions.IgnoreCase))
            {
                var tag = match.Groups[1].Value;
                if (tag.StartsWith(prefix, StringComparison.Ordinal) &&
                    Version.TryParse(tag[prefix.Length..], out var version) &&
                    version.Build >= 0 && version.Revision < 0 && version >= minimum)
                    versions.Add(version);
            }
            if (!html.Contains($"href=\"{releasePath}?page={page + 1}\">Next</a>", StringComparison.OrdinalIgnoreCase))
                break;
        }

        foreach (var version in versions.OrderByDescending(version => version))
        {
            var tag = prefix + version;
            var assetHtml = await client.GetStringAsync($"{ReleaseSite}/expanded_assets/{tag}", token);
            var name = packageName(version);
            var href = $"href=\"{releasePath}/download/{tag}/{name}\"";
            var uri = new Uri(DownloadRoot + tag + "/" + name);
            if (!assetHtml.Contains(href, StringComparison.OrdinalIgnoreCase)) continue;
            if (!requireDigest)
            {
                if (assetHtml.Contains($"href=\"{releasePath}/download/{tag}/SHA256SUMS.txt\"", StringComparison.OrdinalIgnoreCase))
                    return new ComponentRelease(version, uri, 0, null);
                continue;
            }

            var digest = ReadWebsiteDigest(assetHtml, href);
            if (digest is null) continue;
            using var request = new HttpRequestMessage(HttpMethod.Head, uri);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
            if (response.IsSuccessStatusCode && response.Content.Headers.ContentLength is > 0 and var bytes)
                return new ComponentRelease(version, uri, bytes, digest);
        }
        return null;
    }

    internal static string? ReadWebsiteDigest(string assets, string href)
    {
        foreach (Match entry in Regex.Matches(assets, @"<li\b[^>]*>.*?</li>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
        {
            if (!entry.Value.Contains(href, StringComparison.OrdinalIgnoreCase)) continue;
            var hash = Regex.Match(entry.Value, @"sha256:([0-9a-fA-F]{64})\b");
            return hash.Success ? hash.Groups[1].Value : null;
        }
        return null;
    }

    internal static ComponentRelease? Select(JsonElement releases, string prefix, Version minimum,
        Func<Version, string> packageName, bool requireDigest)
    {
        ComponentRelease? best = null;
        foreach (var release in releases.EnumerateArray())
        {
            var tag = release.GetProperty("tag_name").GetString();
            // Component-only releases use GitHub's prerelease flag to stay off the app's latest-release feed.
            // The numeric component tag and exact installable filename determine this feed.
            if (release.GetProperty("draft").GetBoolean() ||
                tag is null || !tag.StartsWith(prefix, StringComparison.Ordinal) ||
                !Version.TryParse(tag[prefix.Length..], out var version) || version.Build < 0 ||
                version.Revision >= 0 || version < minimum || best is not null && version <= best.Version)
                continue;

            var name = packageName(version);
            var root = DownloadRoot + tag + "/";
            var url = root + name;
            var assets = release.GetProperty("assets");
            if (!requireDigest && !assets.EnumerateArray().Any(
                asset => asset.GetProperty("name").GetString() == "SHA256SUMS.txt" &&
                    asset.GetProperty("browser_download_url").GetString() == root + "SHA256SUMS.txt"))
                continue;
            foreach (var asset in assets.EnumerateArray())
            {
                if (asset.GetProperty("name").GetString() != name ||
                    asset.GetProperty("browser_download_url").GetString() != url ||
                    !asset.GetProperty("size").TryGetInt64(out var size) || size <= 0)
                    continue;
                string? sha256 = null;
                if (asset.TryGetProperty("digest", out var digest) && digest.ValueKind == JsonValueKind.String)
                {
                    var value = digest.GetString();
                    if (value is { Length: 71 } && value.StartsWith("sha256:", StringComparison.Ordinal) &&
                        value[7..].All(Uri.IsHexDigit)) sha256 = value[7..];
                }

                if (!requireDigest || sha256 is not null)
                    best = new ComponentRelease(version, new Uri(url), size, sha256);
                break;
            }
        }
        return best;
    }
}
