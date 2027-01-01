using System.Globalization;
using System.Net;

namespace SynapseAdmin.Demo.Data;

/// <summary>Draws the demo's avatars and pictures as SVG, so the demo needs no image files or licenses.</summary>
internal static class SampleImages
{
    private const string AvatarPrefix = "avatar-";

    public static string Create(string mediaId)
    {
        // A stable hash: string.GetHashCode differs between runs.
        var seed = mediaId.Aggregate(17, (hash, c) => unchecked(hash * 31 + c)) & 0x7fffffff;
        // Spreads neighbouring IDs such as hiking-1 and hiking-2 over the whole range.
        seed = (int)(seed * 2654435761L % int.MaxValue);
        var hue = (seed % 360).ToString(CultureInfo.InvariantCulture);
        if (mediaId.StartsWith(AvatarPrefix, StringComparison.Ordinal))
        {
            var initial = WebUtility.HtmlEncode(mediaId[AvatarPrefix.Length..][..1].ToUpperInvariant());
            return $"""
                <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 96 96" width="96" height="96"><rect width="96" height="96" fill="hsl({hue},45%,42%)"/><text x="48" y="64" font-family="sans-serif" font-size="46" fill="#fff" text-anchor="middle">{initial}</text></svg>
                """;
        }

        var sun = 90 + seed % 220;
        var peak = 60 + seed / 7 % 60;
        return $"""
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 400 260" width="400" height="260"><rect width="400" height="260" fill="hsl({hue},55%,72%)"/><circle cx="{sun}" cy="70" r="28" fill="#fff4c2"/><path d="M0 200 L110 {peak} L210 200 L290 {peak + 30} L400 190 V260 H0Z" fill="hsl({hue},30%,38%)"/><path d="M0 215 Q100 180 200 212 T400 205 V260 H0Z" fill="hsl({hue},35%,24%)"/></svg>
            """;
    }
}
