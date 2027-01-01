using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;

namespace SynapseAdmin.Demo.Snapshot;

/// <summary>
/// Maps the app's URLs to folders of the static site. IDs and query strings become short folder names, because a static
/// host can't tell query strings apart and <c>!</c>, <c>@</c> and <c>:</c> make poor folder names.
/// </summary>
/// <param name="preparedEventIds">The events that get a page.</param>
/// <param name="onlyIds">If given, only these users and rooms get pages.</param>
public sealed partial class SitePaths(IEnumerable<string> preparedEventIds, IReadOnlySet<string>? onlyIds = null)
{
    private static readonly HashSet<string> MenuPages =
    [
        "", "rooms", "room-directory", "users", "reports", "event-forensics", "federation", "notices", "tokens",
        "background-updates", "media-maintenance", "about"
    ];

    private readonly HashSet<string> _eventIds = [.. preparedEventIds];

    /// <summary>
    /// The folder of an app URL such as <c>/rooms/!lobby:example.org</c>, without slashes at its ends, or <c>null</c>
    /// if the demo has no page for it.
    /// </summary>
    public string? ToFolder(string appUrl)
    {
        var query = appUrl.IndexOf('?');
        var path = (query < 0 ? appUrl : appUrl[..query]).Trim('/');
        var parameters = QueryHelpers.ParseQuery(query < 0 ? "" : appUrl[query..]);

        if (path == "event-forensics" && parameters.TryGetValue("eventId", out var eventId))
        {
            return _eventIds.Contains(eventId.ToString()) ? $"event-forensics/{Slug(eventId.ToString())}" : null;
        }
        if (query >= 0) return null;
        if (MenuPages.Contains(path)) return path;

        var parts = path.Split('/').Select(Uri.UnescapeDataString).ToArray();
        if (onlyIds != null && parts.Length > 1 && !onlyIds.Contains(parts[1])) return null;
        return parts switch
        {
            ["users", var id] when id.StartsWith('@') => $"users/{Slug(id)}",
            ["rooms", var id] when id.StartsWith('!') => $"rooms/{Slug(id)}",
            ["rooms", var id, "gallery"] when id.StartsWith('!') => $"rooms/{Slug(id)}/gallery",
            _ => null
        };
    }

    /// <summary>The folder of one tab of a page: the first tab is the page itself.</summary>
    public static string ToTabFolder(string pageFolder, int index, string title) =>
        index == 0 ? pageFolder : $"{pageFolder}/{Slug(title)}";

    /// <summary>The link from a page in <paramref name="fromFolder"/> to another folder or file of the site.</summary>
    public static string ToRelativeLink(string fromFolder, string target, bool isFile = false)
    {
        var up = fromFolder.Length == 0 ? "./" : string.Concat(Enumerable.Repeat("../", fromFolder.Split('/').Length));
        return target.Length == 0 ? up : isFile ? up + target : $"{up}{target}/";
    }

    /// <summary>The media ID in a <c>/Media/…?mxc=mxc://server/id</c> URL, or <c>null</c> for any other URL.</summary>
    public static string? MediaIdOf(string appUrl)
    {
        if (!appUrl.StartsWith("/Media/", StringComparison.Ordinal)) return null;
        var mxc = QueryHelpers.ParseQuery(new Uri(new Uri("http://localhost"), appUrl).Query)["mxc"].ToString();
        return mxc.Length == 0 ? null : mxc[(mxc.LastIndexOf('/') + 1)..];
    }

    /// <summary><c>@alice:example.org</c> becomes <c>alice</c>, <c>State Events</c> becomes <c>state-events</c>.</summary>
    private static string Slug(string value)
    {
        var colon = value.IndexOf(':');
        var local = colon < 0 ? value : value[..colon];
        return NotInSlug().Replace(local.ToLowerInvariant(), "-").Trim('-');
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotInSlug();
}
