using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SynapseAdmin.Controllers;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Tests.Components;
using SynapseAdmin.TestSupport;
using Xunit;

namespace SynapseAdmin.Tests;

/// <summary>
/// <see cref="AuthController"/>'s sign-out and the plain-HTTP warning of its sign-in (#693), as unit tests against a
/// recording authentication service. <see cref="SecurityInfrastructureTests"/> covers the sign-in's bridge, antiforgery
/// binding and cookie through the whole pipeline.
/// </summary>
public sealed class AuthControllerTests
{
    private const string PlainHttpTemplate =
        "SignIn executed over plain HTTP on non-localhost host ({Host}). Browser will reject the Secure authentication cookie unless accessed via HTTPS or a reverse proxy forwarding X-Forwarded-Proto: https.";

    private readonly RecordingLogger<AuthController> _logger = new();
    private readonly RecordingAuthenticationService _authentication = new();

    // ---- SignOutAction --------------------------------------------------------------------------------------------

    /// <summary>Sign-out removes the cookie and sends the browser to the app's root, a local redirect.</summary>
    [Theory]
    [InlineData("@alice:example.com", "@alice:example.com")]
    [InlineData(null, "")]
    public async Task SignOutAction_SignsCookieOut_AndRedirectsLocallyToRoot(string? userId, string loggedUserId)
    {
        var controller = CreateController(out var context);
        if (userId != null)
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], "Cookies"));
        }

        var result = await controller.SignOutAction();

        var redirect = Assert.IsType<LocalRedirectResult>(result);
        Assert.Equal("~/", redirect.Url);
        Assert.False(redirect.Permanent);
        Assert.Equal([CookieAuthenticationDefaults.AuthenticationScheme], _authentication.SignedOutSchemes);
        Assert.Empty(_authentication.SignIns);
        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Equal("SignOut initiated for user {UserId}", entry.Template);
        Assert.Equal(loggedUserId, entry.Arguments["UserId"]);
    }

    // ---- SignIn: plain-HTTP warning -------------------------------------------------------------------------------

    /// <summary>
    /// A sign-in over plain HTTP on a host other than loopback logs that the browser will drop the <c>Secure</c> cookie.
    /// Loopback names and HTTPS log no warning. The cookie is issued in every case.
    /// </summary>
    [Theory]
    [InlineData(false, "admin.example.com", true)]
    [InlineData(false, "admin.example.com:8080", true)]
    [InlineData(false, "192.168.1.10:5235", true)]
    [InlineData(false, "localhost", false)]
    [InlineData(false, "LocalHost:5235", false)]
    [InlineData(false, "127.0.0.1:5235", false)]
    [InlineData(false, "[::1]:5235", false)]
    [InlineData(false, "[::1]", false)]
    [InlineData(true, "admin.example.com", false)]
    [InlineData(true, "admin.example.com:8443", false)]
    public async Task SignIn_PlainHttpOnNonLoopbackHost_LogsWarning(bool https, string host, bool expectWarning)
    {
        var controller = CreateController(out var context);
        context.Request.Scheme = https ? "https" : "http";
        context.Request.Host = new HostString(host);

        var result = await controller.SignIn(new AuthController.SignInRequest("bridge-key"));

        Assert.IsType<NoContentResult>(result);
        Assert.Equal(CookieAuthenticationDefaults.AuthenticationScheme, Assert.Single(_authentication.SignIns));
        var warnings = _logger.Entries.Where(e => e.Level == LogLevel.Warning).ToList();
        if (expectWarning)
        {
            var warning = Assert.Single(warnings);
            Assert.Equal(PlainHttpTemplate, warning.Template);
            Assert.Equal(host, warning.Arguments["Host"]);
        }
        else
        {
            Assert.Empty(warnings);
        }
    }

    /// <summary>
    /// A bare <c>::1</c> in the <c>Host</c> header logs no warning either: <see cref="HostString"/> brackets an IPv6 host,
    /// so it reaches the loopback check as <c>[::1]</c>. (The check's own <c>"::1"</c> comparison therefore never
    /// matches.)
    /// </summary>
    [Fact]
    public async Task SignIn_BareIPv6LoopbackHostHeader_LogsNoWarning()
    {
        var controller = CreateController(out var context);
        context.Request.Scheme = "http";
        context.Request.Headers.Host = "::1";
        Assert.Equal("[::1]", context.Request.Host.Host);

        await controller.SignIn(new AuthController.SignInRequest("bridge-key"));

        Assert.DoesNotContain(_logger.Entries, e => e.Level == LogLevel.Warning);
    }

    // ---- Helpers --------------------------------------------------------------------------------------------------

    private AuthController CreateController(out DefaultHttpContext context)
    {
        context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection()
                .AddSingleton<IAuthenticationService>(_authentication)
                .BuildServiceProvider(),
        };
        // ValidateRequestAsync returns a completed task: the request passes antiforgery.
        var antiforgery = Stub.Create<IAntiforgery>();
        return new AuthController(new AcceptingBridge(), antiforgery, Options.Create(new AntiforgeryOptions()), _logger)
        {
            ControllerContext = new ControllerContext { HttpContext = context },
        };
    }

    /// <summary>A bridge that accepts every key, so <see cref="AuthController.SignIn"/> reaches the cookie.</summary>
    private sealed class AcceptingBridge : ISessionBridgeService
    {
        public string CreateBridge(string homeserver, string accessToken, string userId, string username, string bindingToken) =>
            throw new NotSupportedException();

        public bool TryConsumeBridge(string? key, string? bindingToken,
            out (string Homeserver, string AccessToken, string UserId, string Username) data)
        {
            data = ("https://matrix.example.com", "syt_token", "@alice:example.com", "alice");
            return true;
        }
    }

    /// <summary>Records the schemes signed in and out; the other operations aren't used.</summary>
    private sealed class RecordingAuthenticationService : IAuthenticationService
    {
        public List<string?> SignIns { get; } = [];
        public List<string?> SignedOutSchemes { get; } = [];

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties)
        {
            SignIns.Add(scheme);
            return Task.CompletedTask;
        }

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
        {
            SignedOutSchemes.Add(scheme);
            return Task.CompletedTask;
        }

        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) => throw new NotSupportedException();
        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => throw new NotSupportedException();
        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => throw new NotSupportedException();
    }
}
