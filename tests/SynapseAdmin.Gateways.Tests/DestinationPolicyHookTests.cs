using System.Collections.Concurrent;
using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using SynapseAdmin.Infrastructure.Gateways;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Tests.TestSupport;
using Xunit;

namespace SynapseAdmin.Tests;

/// <summary>
/// The gateway's side of the destination policy (ADR 0007): <see cref="HomeserverDiscoveryClient"/> asks the policy it
/// is given about the entered URL, every URL it requests (delegated or redirected) and every address it connects to,
/// and a refusal ends discovery or login before the next request. The app's rules themselves are tested in
/// <c>HomeserverDestinationPolicyTests</c> (SynapseAdmin.Tests).
/// </summary>
public sealed class DestinationPolicyHookTests : IDisposable
{
    private readonly LoopbackServer _target;
    private readonly LoopbackServer _entry;

    /// <summary>
    /// The entry server delegates the client API to the target, and redirects its server delegation to the target,
    /// which serves federation and login.
    /// </summary>
    public DestinationPolicyHookTests()
    {
        _target = new LoopbackServer(req => req.Path switch
        {
            "/.well-known/matrix/server" => (200, $$"""{"m.server":"{{_target!.BaseUrl}}"}""", null),
            "/_matrix/federation/v1/version" => (200, """{"server":{"name":"Synapse","version":"1.165.0"}}""", null),
            "/_matrix/client/v3/login" => (200, """{"access_token":"syt_token","user_id":"@alice:example.com","device_id":"D"}""", null),
            _ => (404, "{}", null)
        });
        _entry = new LoopbackServer(req => req.Path switch
        {
            "/.well-known/matrix/client" => (200, $$$"""{"m.homeserver":{"base_url":"{{{_target.BaseUrl}}}"}}""", null),
            "/.well-known/matrix/server" => (302, "", $"{_target.BaseUrl}/.well-known/matrix/server"),
            _ => (404, "{}", null)
        });
    }

    public void Dispose()
    {
        _entry.Dispose();
        _target.Dispose();
    }

    [Fact]
    public async Task DiscoveryAndLogin_AskThePolicy_ForEveryUrlAndAddress()
    {
        var policy = new RecordingPolicy(refuse: _ => false);
        using var discovery = new HomeserverDiscoveryClient(policy, NullLogger<HomeserverDiscoveryClient>.Instance);

        var endpoints = await discovery.DiscoverAsync(_entry.BaseUrl);
        await discovery.LoginAsync(endpoints.ClientUrl, "alice", "S3cret");

        string E(string path = "/") => $"{_entry.BaseUrl}{path}";
        string T(string path = "/") => $"{_target.BaseUrl}{path}";
        Assert.Equal(
        [
            $"entry {E()}",
            $"hop {E("/.well-known/matrix/client")}",
            $"address 127.0.0.1:{_entry.Port} 127.0.0.1",
            $"hop {T()}", // delegated client URL
            $"hop {E("/.well-known/matrix/server")}",
            $"address 127.0.0.1:{_entry.Port} 127.0.0.1",
            $"hop {T("/.well-known/matrix/server")}", // redirect target
            $"address 127.0.0.1:{_target.Port} 127.0.0.1",
            $"hop {T()}", // delegated server URL
            $"hop {T("/_matrix/federation/v1/version")}",
            $"address 127.0.0.1:{_target.Port} 127.0.0.1",
            $"hop {T("/_matrix/client/v3/login")}",
            $"address 127.0.0.1:{_target.Port} 127.0.0.1",
        ], policy.Calls);
    }

    /// <summary>A refusal at each kind of check ends discovery before the target server is contacted.</summary>
    [Theory]
    [InlineData("entry")]
    [InlineData("delegated client URL")]
    [InlineData("redirect target")]
    [InlineData("target address")]
    public async Task Refusal_EndsDiscovery_BeforeTheNextRequest(string refused)
    {
        Func<string, bool> refuse = refused switch
        {
            "entry" => call => call.StartsWith("entry ", StringComparison.Ordinal),
            "delegated client URL" => call => call == $"hop {_target.BaseUrl}/",
            "redirect target" => call => call == $"hop {_target.BaseUrl}/.well-known/matrix/server",
            "target address" => call => call == $"address 127.0.0.1:{_target.Port} 127.0.0.1",
            _ => throw new ArgumentOutOfRangeException(nameof(refused))
        };
        using var discovery = new HomeserverDiscoveryClient(new RecordingPolicy(refuse), NullLogger<HomeserverDiscoveryClient>.Instance);

        await Assert.ThrowsAsync<HomeserverNotAllowedException>(() => discovery.DiscoverAsync(_entry.BaseUrl));

        Assert.Empty(_target.Requests);
        if (refused == "entry")
        {
            Assert.Empty(_entry.Requests);
        }
    }

    /// <summary>A refused login URL means the credentials are never sent.</summary>
    [Fact]
    public async Task RefusedLoginUrl_SendsNoCredentials()
    {
        var policy = new RecordingPolicy(call => call == $"hop {_target.BaseUrl}/_matrix/client/v3/login");
        using var discovery = new HomeserverDiscoveryClient(policy, NullLogger<HomeserverDiscoveryClient>.Instance);
        var endpoints = await discovery.DiscoverAsync(_entry.BaseUrl);

        await Assert.ThrowsAsync<HomeserverNotAllowedException>(() => discovery.LoginAsync(endpoints.ClientUrl, "alice", "S3cret"));

        Assert.DoesNotContain(_target.Requests, r => r.Method == "POST");
    }

    /// <summary>Records each check as <c>entry URL</c>, <c>hop URL</c> or <c>address host:port address</c>, and refuses the chosen ones.</summary>
    private sealed class RecordingPolicy(Func<string, bool> refuse) : IHomeserverDestinationPolicy
    {
        private readonly ConcurrentQueue<string> _calls = new();

        public IReadOnlyList<string> Calls => _calls.ToArray();

        public bool HasAllowlist => false;

        public void EnsureEntryAllowed(Uri uri) => Check($"entry {uri.AbsoluteUri}");

        public void EnsureHopAllowed(Uri uri) => Check($"hop {uri.AbsoluteUri}");

        public bool IsAddressAllowed(string host, int port, IPAddress address) => Record($"address {host}:{port} {address}");

        public string Describe() => "recording test policy";

        private void Check(string call)
        {
            if (!Record(call))
            {
                throw new HomeserverNotAllowedException($"Refused by the test policy: {call}");
            }
        }

        private bool Record(string call)
        {
            _calls.Enqueue(call);
            return !refuse(call);
        }
    }
}
