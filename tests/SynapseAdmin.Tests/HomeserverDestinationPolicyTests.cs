using System.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using SynapseAdmin.Gateways.Infrastructure;
using SynapseAdmin.Infrastructure.Security;
using SynapseAdmin.Gateways.Models;
using SynapseAdmin.TestSupport;
using Xunit;

namespace SynapseAdmin.Tests;

public class HomeserverDestinationPolicyTests
{
    // ---- Policy rules -------------------------------------------------------------------------

    [Theory]
    [InlineData("https://matrix.org")]
    [InlineData("https://matrix.example.com:8448")]
    [InlineData("https://8.8.8.8")]
    public void EmptyAllowlist_AllowsPublicHttps(string url)
    {
        var policy = HomeserverDestinationPolicy.FromConfiguration(null);

        policy.EnsureEntryAllowed(new Uri(url));
    }

    [Theory]
    [InlineData("http://matrix.org")]                 // cleartext without allowlist entry
    [InlineData("https://127.0.0.1")]                 // loopback
    [InlineData("https://[::1]")]                     // IPv6 loopback
    [InlineData("https://169.254.169.254")]           // link-local / cloud metadata
    [InlineData("https://10.1.2.3")]                  // RFC 1918
    [InlineData("https://172.20.0.5")]                // RFC 1918 (Docker bridge)
    [InlineData("https://192.168.1.10")]              // RFC 1918
    [InlineData("https://100.64.0.1")]                // CGNAT
    [InlineData("https://[fd00::1]")]                 // ULA
    [InlineData("https://[fe80::1]")]                 // IPv6 link-local
    [InlineData("https://[::ffff:127.0.0.1]")]        // IPv4-mapped loopback
    [InlineData("https://0.0.0.0")]                   // unspecified
    [InlineData("https://user:pw@matrix.org")]        // user info
    public void EmptyAllowlist_RefusesCleartextAndInternalTargets(string url)
    {
        var policy = HomeserverDestinationPolicy.FromConfiguration(null);

        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri(url)));
    }

    [Fact]
    public void Allowlist_IsHardGateForEntryHost_ButNotForDelegatedHops()
    {
        var policy = HomeserverDestinationPolicy.FromConfiguration("matrix.org");

        policy.EnsureEntryAllowed(new Uri("https://matrix.org"));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri("https://example.com")));

        // A delegated public host (matrix.org -> matrix-client.matrix.org) does not need its own entry.
        policy.EnsureHopAllowed(new Uri("https://matrix-client.matrix.org"));
    }

    [Fact]
    public void HttpAllowlistEntry_PermitsCleartextAndInternalAddressForThatHostAndPortOnly()
    {
        var policy = HomeserverDestinationPolicy.FromConfiguration("http://synapse:8008");

        policy.EnsureEntryAllowed(new Uri("http://synapse:8008"));
        policy.EnsureEntryAllowed(new Uri("https://synapse:8008"));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri("http://synapse:8009")));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri("http://other:8008")));

        var dockerAddress = IPAddress.Parse("172.18.0.2");
        Assert.True(policy.IsAddressAllowed("synapse", 8008, dockerAddress));
        Assert.False(policy.IsAddressAllowed("synapse", 8009, dockerAddress));
        Assert.False(policy.IsAddressAllowed("other", 8008, dockerAddress));
        Assert.True(policy.IsAddressAllowed("other", 443, IPAddress.Parse("93.184.215.14")));
    }

    [Fact]
    public void HostAllowlistEntry_DoesNotPermitCleartext()
    {
        var policy = HomeserverDestinationPolicy.FromConfiguration("synapse.lan:8448");

        policy.EnsureEntryAllowed(new Uri("https://synapse.lan:8448"));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri("http://synapse.lan:8448")));
    }

    [Fact]
    public void CidrAllowlistEntry_ExemptsAddressesFromInternalRule()
    {
        var policy = HomeserverDestinationPolicy.FromConfiguration("10.0.0.0/8; matrix.lan");

        Assert.True(policy.IsAddressAllowed("any.host", 443, IPAddress.Parse("10.4.5.6")));
        Assert.False(policy.IsAddressAllowed("any.host", 443, IPAddress.Parse("192.168.0.1")));
        policy.EnsureEntryAllowed(new Uri("https://10.4.5.6"));
    }

    [Fact]
    public void AllowlistWithOnlyInvalidEntries_FailsClosed()
    {
        var invalid = new List<string>();
        var policy = HomeserverDestinationPolicy.FromConfiguration("https://matrix.example.com/invalid-path", invalid.Add);

        Assert.Single(invalid);
        Assert.True(policy.HasAllowlist);
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri("https://matrix.org")));
        Assert.Contains("ALL homeservers are refused", policy.Describe());
    }

    [Fact]
    public void ExplicitDefaultPortInHostEntry_IsNotTreatedAsWildcard()
    {
        var policy = HomeserverDestinationPolicy.FromConfiguration("synapse.lan:443");

        policy.EnsureEntryAllowed(new Uri("https://synapse.lan"));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri("https://synapse.lan:8448")));
        Assert.False(policy.IsAddressAllowed("synapse.lan", 8448, IPAddress.Parse("10.0.0.5")));
        Assert.True(policy.IsAddressAllowed("synapse.lan", 443, IPAddress.Parse("10.0.0.5")));
    }

    [Fact]
    public void HostEntryWithoutPort_MatchesAnyPort()
    {
        var policy = HomeserverDestinationPolicy.FromConfiguration("synapse.lan");

        policy.EnsureEntryAllowed(new Uri("https://synapse.lan:8448"));
    }

    [Fact]
    public void InvalidAllowlistEntries_AreReportedAndIgnored()
    {
        var invalid = new List<string>();
        var policy = HomeserverDestinationPolicy.FromConfiguration("ftp://x, 10.0.0.0/99, https://ok.example/path, good.example", invalid.Add);

        Assert.Equal(["ftp://x", "10.0.0.0/99", "https://ok.example/path"], invalid);
        Assert.True(policy.HasAllowlist);
        Assert.Contains("good.example", policy.Describe());
    }

    // ---- Entry parsing and address forms (#692) ---------------------------------------------------

    /// <summary>
    /// Blank entries are skipped, so a value of only separators or whitespace means no allowlist, not one that refuses
    /// every homeserver.
    /// </summary>
    [Fact]
    public void BlankEntries_AreSkipped_AndLeaveNoAllowlist()
    {
        var invalid = new List<string>();

        var direct = new HomeserverDestinationPolicy(["", " ", "\t"], invalid.Add);
        var configured = HomeserverDestinationPolicy.FromConfiguration(" , ;; ", invalid.Add);

        Assert.Empty(invalid);
        foreach (var policy in new[] { direct, configured })
        {
            Assert.False(policy.HasAllowlist);
            policy.EnsureEntryAllowed(new Uri("https://matrix.org"));
        }
    }

    /// <summary>An IPv4-mapped IPv6 address is judged as the IPv4 address it carries.</summary>
    [Theory]
    [InlineData("::ffff:127.0.0.1", true)]
    [InlineData("::ffff:10.0.0.1", true)]
    [InlineData("::ffff:169.254.169.254", true)]
    [InlineData("::ffff:192.168.1.10", true)]
    [InlineData("::ffff:8.8.8.8", false)]
    public void IsInternal_JudgesIPv4MappedAddressesAsIPv4(string address, bool expected)
    {
        Assert.Equal(expected, HomeserverDestinationPolicy.IsInternal(IPAddress.Parse(address)));
    }

    /// <summary>
    /// A host name that resolves to an IPv4-mapped internal address is refused at connect time, and a mapped address in a
    /// listed network is allowed.
    /// </summary>
    [Fact]
    public void ResolvedIPv4MappedAddress_IsCheckedAsIPv4()
    {
        var open = HomeserverDestinationPolicy.FromConfiguration(null);
        var listed = HomeserverDestinationPolicy.FromConfiguration("10.0.0.0/8");

        Assert.False(open.IsAddressAllowed("matrix.example", 443, IPAddress.Parse("::ffff:169.254.169.254")));
        Assert.False(open.IsAddressAllowed("matrix.example", 443, IPAddress.Parse("::ffff:10.0.0.5")));
        Assert.True(open.IsAddressAllowed("matrix.example", 443, IPAddress.Parse("::ffff:8.8.8.8")));
        Assert.True(listed.IsAddressAllowed("matrix.example", 443, IPAddress.Parse("::ffff:10.0.0.5")));
        Assert.False(listed.IsAddressAllowed("matrix.example", 443, IPAddress.Parse("::ffff:192.168.0.1")));
    }

    /// <summary>An IPv4-mapped address typed as the homeserver matches the IPv4 network listed for it, and only that one.</summary>
    [Fact]
    public void IPv4MappedHostLiteral_MatchesTheListedIPv4Network()
    {
        var policy = HomeserverDestinationPolicy.FromConfiguration("10.0.0.0/8");

        policy.EnsureEntryAllowed(new Uri("https://[::ffff:10.0.0.5]"));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri("https://[::ffff:192.168.0.1]")));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri("https://[::ffff:127.0.0.1]")));
    }

    /// <summary>A bare IP entry lists that one address, on any port, whatever host name resolves to it.</summary>
    [Theory]
    [InlineData("10.0.0.5", "10.0.0.5", "10.0.0.6")]
    [InlineData("fd00::1", "fd00::1", "fd00::2")]
    [InlineData("[fd00::1]", "fd00::1", "fd00::2")]
    public void SingleAddressEntry_ListsExactlyThatAddress(string entry, string listed, string neighbour)
    {
        var invalid = new List<string>();
        var policy = HomeserverDestinationPolicy.FromConfiguration(entry, invalid.Add);

        Assert.Empty(invalid);
        Assert.True(policy.IsAddressAllowed("synapse.lan", 8448, IPAddress.Parse(listed)));
        Assert.True(policy.IsAddressAllowed("other.lan", 443, IPAddress.Parse(listed)));
        Assert.False(policy.IsAddressAllowed("synapse.lan", 8448, IPAddress.Parse(neighbour)));
        var host = listed.Contains(':') ? $"[{listed}]" : listed;
        policy.EnsureEntryAllowed(new Uri($"https://{host}:8448"));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri($"https://{(neighbour.Contains(':') ? $"[{neighbour}]" : neighbour)}")));
    }

    /// <summary>
    /// An address with a port is a <c>host:port</c> entry: HTTPS to that address on that port only. It doesn't list the
    /// address for a host name that resolves to it.
    /// </summary>
    [Theory]
    [InlineData("10.0.0.5:8448", "10.0.0.5", "10.0.0.5")]
    [InlineData("[fd00::1]:8448", "[fd00::1]", "fd00::1")]
    public void AddressWithPortEntry_ListsThatPortOnly(string entry, string uriHost, string address)
    {
        var invalid = new List<string>();
        var policy = HomeserverDestinationPolicy.FromConfiguration(entry, invalid.Add);

        Assert.Empty(invalid);
        policy.EnsureEntryAllowed(new Uri($"https://{uriHost}:8448"));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri($"https://{uriHost}:9000")));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri($"https://{uriHost}")));
        Assert.False(policy.IsAddressAllowed(address, 9000, IPAddress.Parse(address)));
        Assert.False(policy.IsAddressAllowed("synapse.lan", 8448, IPAddress.Parse(address)));
    }

    /// <summary>Entries that are no host, URL, network or address are reported, and the allowlist refuses everything else.</summary>
    [Theory]
    [InlineData("matrix.org/path")]
    [InlineData("matrix.org?x=1")]
    [InlineData("bad host")]
    [InlineData("https://")]
    [InlineData("http://matrix.org/_matrix")]
    public void UnparseableEntry_IsReported_AndFailsClosed(string entry)
    {
        var invalid = new List<string>();
        var policy = HomeserverDestinationPolicy.FromConfiguration(entry, invalid.Add);

        Assert.Equal([entry], invalid);
        Assert.True(policy.HasAllowlist);
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri("https://matrix.org")));
    }

    /// <summary>Only absolute http(s) URLs pass, at the entry and on every hop, even for a listed host.</summary>
    [Fact]
    public void NonHttpOrRelativeUrl_IsRefused()
    {
        var policy = HomeserverDestinationPolicy.FromConfiguration("matrix.org");

        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureEntryAllowed(new Uri("ftp://matrix.org")));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureHopAllowed(new Uri("ftp://matrix.org")));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureHopAllowed(new Uri("file:///etc/passwd")));
        Assert.Throws<HomeserverNotAllowedException>(() => policy.EnsureHopAllowed(new Uri("/_matrix/client/versions", UriKind.Relative)));
    }

    // ---- End-to-end against controlled loopback endpoints ----------------------------------------

    [Fact]
    public async Task ApprovedInternalHomeserver_LogsInOverAllowlistedHttp()
    {
        using var homeserver = new LoopbackServer(req => req.Path switch
        {
            "/_matrix/client/versions" => (200, """{"versions":["v1.11"]}""", null),
            "/_matrix/client/v3/login" => (200, """{"access_token":"syt_ok","user_id":"@alice:internal","device_id":"DEV"}""", null),
            _ => (404, """{"errcode":"M_UNRECOGNIZED"}""", null)
        });
        var gateway = CreateGateway($"http://127.0.0.1:{homeserver.Port}");

        var login = await gateway.LoginAsync(homeserver.BaseUrl, "alice", "S3cret");

        Assert.Equal("syt_ok", login.AccessToken);
        var loginRequest = Assert.Single(homeserver.Requests, r => r.Path == "/_matrix/client/v3/login");
        Assert.Equal("POST", loginRequest.Method);
        Assert.Contains("\"password\":\"S3cret\"", loginRequest.Body);
    }

    [Fact]
    public async Task DirectInternalHomeserver_IsRefusedBeforeAnyRequest()
    {
        using var homeserver = new LoopbackServer(_ => (200, "{}", null));
        var gateway = CreateGateway(allowlist: null);

        await Assert.ThrowsAsync<HomeserverNotAllowedException>(() => gateway.LoginAsync(homeserver.BaseUrl, "alice", "S3cret"));

        Assert.Empty(homeserver.Requests);
    }

    [Fact]
    public async Task UnlistedHomeserver_IsRefusedByAllowlistBeforeAnyRequest()
    {
        using var homeserver = new LoopbackServer(_ => (200, "{}", null));
        var gateway = CreateGateway("https://matrix.example.com");

        await Assert.ThrowsAsync<HomeserverNotAllowedException>(() => gateway.ResolveHomeserverAsync(homeserver.BaseUrl));

        Assert.Empty(homeserver.Requests);
    }

    [Fact]
    public async Task DelegationToUnlistedInternalTarget_IsRefusedAndCredentialsAreNeverSent()
    {
        using var delegated = new LoopbackServer(_ => (200, """{"access_token":"x","user_id":"@x:y"}""", null));
        using var entry = new LoopbackServer(req => req.Path == "/.well-known/matrix/client"
            ? (200, $$$"""{"m.homeserver":{"base_url":"http://127.0.0.1:{{{delegated.Port}}}"}}""", null)
            : (404, "{}", null));
        var gateway = CreateGateway($"http://127.0.0.1:{entry.Port}");

        await Assert.ThrowsAsync<HomeserverNotAllowedException>(() => gateway.LoginAsync(entry.BaseUrl, "alice", "S3cret"));

        Assert.Empty(delegated.Requests);
    }

    [Fact]
    public async Task DelegationToHostnameResolvingInternally_IsRefusedAtConnectTime()
    {
        // "localhost" passes the string check (it is not an IP literal) but resolves to loopback;
        // the connect-time check must refuse it before any TCP connection is opened.
        using var delegated = new LoopbackServer(_ => (200, "{}", null));
        using var entry = new LoopbackServer(req => req.Path == "/.well-known/matrix/client"
            ? (200, $$$"""{"m.homeserver":{"base_url":"https://localhost:{{{delegated.Port}}}"}}""", null)
            : (404, "{}", null));
        var gateway = CreateGateway($"http://127.0.0.1:{entry.Port}");

        var ex = await Assert.ThrowsAsync<HomeserverNotAllowedException>(() => gateway.LoginAsync(entry.BaseUrl, "alice", "S3cret"));

        Assert.Contains("resolved to internal address", ex.Message);
        Assert.Empty(delegated.Requests);
    }

    [Fact]
    public async Task RedirectToUnlistedInternalTarget_IsRefused()
    {
        using var target = new LoopbackServer(_ => (200, """{"m.homeserver":{"base_url":"https://matrix.org"}}""", null));
        using var entry = new LoopbackServer(req => req.Path == "/.well-known/matrix/client"
            ? (302, "", $"http://127.0.0.1:{target.Port}/.well-known/matrix/client")
            : (404, "{}", null));
        var gateway = CreateGateway($"http://127.0.0.1:{entry.Port}");

        await Assert.ThrowsAsync<HomeserverNotAllowedException>(() => gateway.ResolveHomeserverAsync(entry.BaseUrl));

        Assert.Empty(target.Requests);
    }

    [Fact]
    public async Task LoginRedirect_IsNotFollowed()
    {
        using var target = new LoopbackServer(_ => (200, """{"access_token":"x","user_id":"@x:y"}""", null));
        using var homeserver = new LoopbackServer(req => req.Path switch
        {
            "/_matrix/client/versions" => (200, """{"versions":["v1.11"]}""", null),
            "/_matrix/client/v3/login" => (307, "", $"http://127.0.0.1:{target.Port}/_matrix/client/v3/login"),
            _ => (404, "{}", null)
        });
        var gateway = CreateGateway($"http://127.0.0.1:{homeserver.Port},http://127.0.0.1:{target.Port}");

        await Assert.ThrowsAnyAsync<Exception>(() => gateway.LoginAsync(homeserver.BaseUrl, "alice", "S3cret"));

        Assert.Empty(target.Requests);
    }

    private static MatrixAuthGateway CreateGateway(string? allowlist)
    {
        var policy = HomeserverDestinationPolicy.FromConfiguration(allowlist);
        var discovery = new HomeserverDiscoveryClient(policy, NullLogger<HomeserverDiscoveryClient>.Instance);
        return new MatrixAuthGateway(discovery, new MemoryCache(new MemoryCacheOptions()));
    }
}
