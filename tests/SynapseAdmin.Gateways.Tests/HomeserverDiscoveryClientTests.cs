using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SynapseAdmin.Infrastructure.Gateways;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Models.Responses;
using SynapseAdmin.Tests.TestSupport;
using Xunit;

namespace SynapseAdmin.Tests;

/// <summary>
/// Discovery and login through <see cref="HomeserverDiscoveryClient"/> against a homeserver the policy allows. The
/// destination rules themselves, and the discovery client running with them, are tested with the app's policy in
/// <c>HomeserverDestinationPolicyTests</c> (SynapseAdmin.Tests).
/// </summary>
public class HomeserverDiscoveryClientTests
{
    /// <summary>
    /// The homeserver's rate limit reaches callers as the gateway's own <see cref="HomeserverRateLimitedException"/>,
    /// whether it answers with a Matrix error body or not, so that no caller needs a <c>LibMatrix</c> type.
    /// </summary>
    [Theory]
    [InlineData(429, """{"errcode":"M_LIMIT_EXCEEDED","error":"Too many requests"}""")]
    [InlineData(429, "Too Many Requests")]
    public async Task UpstreamRateLimit_IsSurfacedAsRateLimitedException(int status, string body)
    {
        using var homeserver = new LoopbackServer(req => req.Path switch
        {
            "/_matrix/client/versions" => (200, """{"versions":["v1.11"]}""", null),
            "/_matrix/client/v3/login" => (status, body, null),
            _ => (404, "{}", null)
        });
        var gateway = CreateGateway($"http://127.0.0.1:{homeserver.Port}");

        await Assert.ThrowsAsync<HomeserverRateLimitedException>(() => gateway.LoginAsync(homeserver.BaseUrl, "alice", "S3cret"));
    }

    /// <summary>
    /// Any other Matrix error on login is an <see cref="HttpRequestException"/> with the status code, never a
    /// <c>LibMatrix</c> exception. Its message keeps the error code for the log.
    /// </summary>
    [Fact]
    public async Task LoginMatrixError_IsSurfacedAsHttpRequestException()
    {
        using var homeserver = new LoopbackServer(req => req.Path switch
        {
            "/_matrix/client/versions" => (200, """{"versions":["v1.11"]}""", null),
            "/_matrix/client/v3/login" => (403, """{"errcode":"M_FORBIDDEN","error":"Invalid password"}""", null),
            _ => (404, "{}", null)
        });
        var gateway = CreateGateway($"http://127.0.0.1:{homeserver.Port}");

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => gateway.LoginAsync(homeserver.BaseUrl, "alice", "S3cret"));

        Assert.Equal(HttpStatusCode.Forbidden, ex.StatusCode);
        Assert.Contains("M_FORBIDDEN", ex.Message, StringComparison.Ordinal);
    }

    // ---- Discovery URL normalization and failure logging ----------------------------------------

    /// <summary>
    /// The entered, the delegated client and the delegated server URL are each reduced to scheme, authority and path,
    /// without trailing slashes. Query and fragment are dropped, and follow-up requests are built from the result.
    /// </summary>
    [Fact]
    public async Task Discover_NormalizesEnteredAndDelegatedUrls()
    {
        using var target = new LoopbackServer(req => req.Path == "/fed/_matrix/federation/v1/version"
            ? (200, """{"server":{"name":"Synapse","version":"1.120.0"}}""", null)
            : (404, "{}", null));
        using var entry = new LoopbackServer(req => req.Path switch
        {
            "/.well-known/matrix/client" => (200, $$$"""{"m.homeserver":{"base_url":"{{{target.BaseUrl}}}/client/?via=wk#top"}}""", null),
            "/.well-known/matrix/server" => (200, $$$"""{"m.server":"{{{target.BaseUrl}}}/fed/?via=wk"}""", null),
            _ => (404, "{}", null)
        });
        using var discovery = CreateDiscoveryClient($"http://127.0.0.1:{entry.Port},http://127.0.0.1:{target.Port}");

        var endpoints = await discovery.DiscoverAsync($"{entry.BaseUrl}/?via=entry");

        Assert.Equal(new HomeserverEndpoints($"{target.BaseUrl}/client", $"{target.BaseUrl}/fed", "Synapse", "1.120.0"), endpoints);
        Assert.Equal(["/.well-known/matrix/client", "/.well-known/matrix/server"], entry.Requests.Select(r => r.Path));
        Assert.Equal(["/fed/_matrix/federation/v1/version"], target.Requests.Select(r => r.Path));
    }

    /// <summary>
    /// A failed discovery request (unreadable JSON, too many redirects) is logged at Debug level with the exception and
    /// the sanitized URL. The long entry path shows the sanitizer at work: it truncates after 1024 characters.
    /// </summary>
    [Fact]
    public async Task Discover_LogsFailedRequestsAtDebugWithSanitizedUrl()
    {
        using var entry = new LoopbackServer(req =>
            req.Path.EndsWith("/.well-known/matrix/client", StringComparison.Ordinal) ? (200, "not json", null)
            : req.Path.EndsWith("/_matrix/client/versions", StringComparison.Ordinal) ? (302, "", req.Path)
            : (404, "{}", null));
        var logger = new RecordingLogger<HomeserverDiscoveryClient>();
        using var discovery = CreateDiscoveryClient($"http://127.0.0.1:{entry.Port}", logger);
        var entryUrl = $"{entry.BaseUrl}/{new string('a', 1100)}";

        await Assert.ThrowsAsync<InvalidOperationException>(() => discovery.DiscoverAsync(entryUrl));

        Assert.Collection(logger.Entries,
            e => AssertDiscoveryFailureLogged<JsonException>(e, $"{entryUrl}/.well-known/matrix/client"),
            e => AssertDiscoveryFailureLogged<HttpRequestException>(e, $"{entryUrl}/_matrix/client/versions"));
    }

    private static void AssertDiscoveryFailureLogged<TException>(RecordedLog entry, string url) where TException : Exception
    {
        Assert.Equal(LogLevel.Debug, entry.Level);
        Assert.Equal("Discovery request to {Url} failed", entry.Template);
        Assert.Equal(url[..1024] + "...(truncated)", entry.Arguments["Url"]);
        Assert.IsType<TException>(entry.Exception);
    }

    private static MatrixAuthGateway CreateGateway(string? allowlist)
    {
        var policy = new ListedUrlsPolicy(allowlist);
        var discovery = new HomeserverDiscoveryClient(policy, NullLogger<HomeserverDiscoveryClient>.Instance);
        return new MatrixAuthGateway(discovery, new MemoryCache(new MemoryCacheOptions()));
    }

    private static HomeserverDiscoveryClient CreateDiscoveryClient(string allowlist, ILogger<HomeserverDiscoveryClient>? logger = null) =>
        new(new ListedUrlsPolicy(allowlist), logger ?? NullLogger<HomeserverDiscoveryClient>.Instance);

    /// <summary>
    /// Allows exactly the listed base URLs (comma-separated <c>scheme://host:port</c>) and connections to their host and
    /// port, and refuses everything else. The gateway has no policy of its own, and its tests can't use the app's.
    /// </summary>
    private sealed class ListedUrlsPolicy(string? allowlist) : IHomeserverDestinationPolicy
    {
        private readonly HashSet<(string Scheme, string Host, int Port)> _allowed = (allowlist ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(entry => new Uri(entry))
            .Select(uri => (uri.Scheme, uri.Host, uri.Port))
            .ToHashSet();

        public bool HasAllowlist => _allowed.Count > 0;

        public void EnsureEntryAllowed(Uri uri) => EnsureListed(uri);

        public void EnsureHopAllowed(Uri uri) => EnsureListed(uri);

        public bool IsAddressAllowed(string host, int port, IPAddress address) =>
            _allowed.Any(a => string.Equals(a.Host, host, StringComparison.OrdinalIgnoreCase) && a.Port == port);

        public string Describe() => $"test policy: {allowlist}";

        private void EnsureListed(Uri uri)
        {
            if (!_allowed.Contains((uri.Scheme, uri.Host, uri.Port)))
            {
                throw new HomeserverNotAllowedException($"Not listed in the test policy: {uri}");
            }
        }
    }
}
