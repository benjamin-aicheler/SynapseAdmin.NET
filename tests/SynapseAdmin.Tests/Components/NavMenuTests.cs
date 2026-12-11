using System.Net;
using System.Security.Claims;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using MudBlazor;
using SynapseAdmin.Components.Layout;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Resources;
using SynapseAdmin.TestSupport;
using Xunit;

namespace SynapseAdmin.Tests.Components;

/// <summary>
/// The navigation menu (#696). When it opens, it bridges a circuit session that has no authentication cookie yet
/// (<c>CheckSessionSync</c>): only outside the login and auth pages, only with a complete session, and only where the
/// browser keeps a secure cookie (HTTPS or a loopback address). Otherwise it warns that media need HTTPS. Its Logout link
/// signs out through <see cref="IMatrixAuthStateService.LogoutAsync"/>. <see cref="PageLoadSnackbarTests"/> covers the
/// bridge's snackbars.
/// </summary>
public sealed class NavMenuTests : DetailPageTestBase
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly Stub _auth;
    private readonly Stub _cookie;
    private readonly RecordingLogger<NavMenu> _logger = new();
    private readonly Dictionary<string, string?> _session = new()
    {
        [nameof(IMatrixAuthStateService.GetHomeserver)] = "https://matrix.example.com",
        [nameof(IMatrixAuthStateService.GetAccessToken)] = "syt_token",
        [nameof(IMatrixAuthStateService.GetUserId)] = "@alice:example.com",
        [nameof(IMatrixAuthStateService.GetUsername)] = "alice"
    };
    private HttpContext? _httpContext = new DefaultHttpContext();
    private TestNavigationManager _navigation = new("http://localhost/rooms");
    private readonly BunitAuthorizationContext _authorization;

    public NavMenuTests()
    {
        Services.AddSingleton(Stub.Create<IMatrixAuthStateService>(out _auth));
        foreach (var name in _session.Keys) _auth.On(name, _ => _session[name]);
        Services.AddSingleton(Stub.Create<IHttpContextAccessor>(s => s.On("get_HttpContext", _ => _httpContext)));
        Services.AddSingleton(Stub.Create<IAuthCookieService>(out _cookie));
        _cookie.On(nameof(IAuthCookieService.EstablishCookieSessionAsync), _ => Task.FromResult(OperationResult.Ok()));
        Services.AddSingleton<ILogger<NavMenu>>(_logger);
        Services.AddSingleton<NavigationManager>(_ => _navigation);
        _authorization = AddAuthorization();
    }

    private IStringLocalizer<SharedResources> L => Services.GetRequiredService<IStringLocalizer<SharedResources>>();

    private IReadOnlyList<object?[]> Bridges => _cookie.CallsTo(nameof(IAuthCookieService.EstablishCookieSessionAsync));

    private void AssertHttpsWarning()
    {
        Assert.Empty(Bridges);
        AssertSnackbars(new OperationResult { Message = L["HttpsRequiredForMediaWarning"].Value, Severity = Severity.Warning });
        var warning = Assert.Single(_logger.Entries, e => e.Level == LogLevel.Warning);
        Assert.Equal(_navigation.Uri, warning.Arguments["Uri"]);
        Assert.Empty(_navigation.Navigations);
    }

    // ---- CheckSessionSync ------------------------------------------------------------------------------------------

    /// <summary>
    /// A circuit session without the cookie is handed to the bridge with its four values, and the page reloads so that
    /// the request sees the new cookie.
    /// </summary>
    [Fact]
    public void SessionWithoutCookie_IsBridged_AndThePageReloads()
    {
        Render<NavMenu>();

        var args = Assert.Single(Bridges);
        Assert.Equal(["https://matrix.example.com", "syt_token", "@alice:example.com", "alice"], args);
        Assert.Equal([("http://localhost/rooms", true)], _navigation.Navigations);
        Assert.Single(_auth.CallsTo(nameof(IMatrixAuthStateService.GetAuthenticationStateAsync)));
    }

    /// <summary>The login and auth pages never sync, in any casing: the login flow hands the session over itself.</summary>
    [Theory]
    [InlineData("http://localhost/login")]
    [InlineData("http://localhost/Login?Error=SessionBridgeFailed")]
    [InlineData("http://localhost/Auth/SignIn")]
    public void LoginAndAuthPages_DoNotSync(string uri)
    {
        _navigation = new TestNavigationManager(uri);

        Render<NavMenu>();

        Assert.Empty(_auth.CallsTo(nameof(IMatrixAuthStateService.GetAuthenticationStateAsync)));
        Assert.Empty(Bridges);
    }

    /// <summary>Without a circuit session there is nothing to bridge.</summary>
    [Fact]
    public void NoCircuitSession_IsNotBridged()
    {
        _session[nameof(IMatrixAuthStateService.GetUserId)] = null;

        Render<NavMenu>();

        Assert.Empty(Bridges);
        Assert.Empty(SnackbarStub.Calls);
    }

    /// <summary>A request that already carries the cookie needs no bridge.</summary>
    [Fact]
    public void CookieAlreadyPresent_IsNotBridged()
    {
        _httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity([], "Cookies")) };

        Render<NavMenu>();

        Assert.Empty(Bridges);
    }

    /// <summary>A session missing any of the values the cookie needs is not bridged.</summary>
    [Theory]
    [InlineData(nameof(IMatrixAuthStateService.GetHomeserver))]
    [InlineData(nameof(IMatrixAuthStateService.GetAccessToken))]
    [InlineData(nameof(IMatrixAuthStateService.GetUsername))]
    public void IncompleteSession_IsNotBridged(string missing)
    {
        _session[missing] = null;

        Render<NavMenu>();

        Assert.Empty(Bridges);
        Assert.Empty(_navigation.Navigations);
    }

    // ---- CanStoreSecureCookie --------------------------------------------------------------------------------------

    /// <summary>
    /// The browser keeps the secure cookie when the request came over HTTPS (also behind a proxy that says so), when
    /// the page's address is HTTPS, or on a loopback address.
    /// </summary>
    [Theory]
    [InlineData("http://admin.example.com/rooms", "https")]
    [InlineData("https://admin.example.com/rooms", "http")]
    [InlineData("http://localhost/rooms", "http")]
    [InlineData("http://127.0.0.1:5235/rooms", "http")]
    [InlineData("http://[::1]:5235/rooms", "http")]
    public void SecureOrigin_IsBridged(string uri, string requestScheme)
    {
        _navigation = new TestNavigationManager(uri);
        _httpContext!.Request.Scheme = requestScheme;

        Render<NavMenu>();

        Assert.Single(Bridges);
        Assert.Empty(SnackbarStub.Calls);
    }

    /// <summary>
    /// Plain HTTP on another host can't keep the secure cookie: the menu warns that media need HTTPS, logs the
    /// address, and leaves the session as it is.
    /// </summary>
    [Fact]
    public void PlainHttpOnAnotherHost_WarnsInsteadOfBridging()
    {
        _navigation = new TestNavigationManager("http://admin.example.com/rooms");

        Render<NavMenu>();

        AssertHttpsWarning();
    }

    /// <summary>Without an HTTP context (a circuit after its request), only the page's address counts.</summary>
    [Theory]
    [InlineData("http://admin.example.com/rooms", false)]
    [InlineData("https://admin.example.com/rooms", true)]
    public void WithoutHttpContext_TheAddressDecides(string uri, bool bridged)
    {
        _navigation = new TestNavigationManager(uri);
        _httpContext = null;

        Render<NavMenu>();

        if (bridged)
        {
            Assert.Single(Bridges);
        }
        else
        {
            AssertHttpsWarning();
        }
    }

    // ---- Login and Logout links ------------------------------------------------------------------------------------

    /// <summary>A signed-in user gets the Logout link, which signs out through the auth state service with the navigation manager.</summary>
    [Fact]
    public async Task Logout_SignsOutThroughTheAuthStateService()
    {
        _session[nameof(IMatrixAuthStateService.GetUserId)] = null;
        _authorization.SetAuthorized("alice");
        var cut = Render<NavMenu>();
        var links = cut.FindAll(".mud-nav-link").Select(l => WebUtility.HtmlDecode(l.TextContent).Trim()).ToList();
        Assert.Contains(L["Logout"].Value, links);
        Assert.DoesNotContain(L["Login"].Value, links);

        var logout = cut.FindAll(".mud-nav-link").Single(l => WebUtility.HtmlDecode(l.TextContent).Trim() == L["Logout"].Value);
        await cut.InvokeAsync(() => logout.ClickAsync(new MouseEventArgs())).WaitAsync(Timeout);

        var args = Assert.Single(_auth.CallsTo(nameof(IMatrixAuthStateService.LogoutAsync)));
        Assert.Same(_navigation, args[0]);
    }

    /// <summary>Signed out, the menu links the login page instead.</summary>
    [Fact]
    public void SignedOut_ShowsTheLoginLink()
    {
        _session[nameof(IMatrixAuthStateService.GetUserId)] = null;

        var cut = Render<NavMenu>();

        var login = cut.FindAll("a.mud-nav-link").Single(l => WebUtility.HtmlDecode(l.TextContent).Trim() == L["Login"].Value);
        Assert.Equal("login", login.GetAttribute("href"));
        Assert.DoesNotContain(cut.FindAll(".mud-nav-link"), l => WebUtility.HtmlDecode(l.TextContent).Trim() == L["Logout"].Value);
    }

    /// <summary>A navigation manager at a given address that records each navigation instead of performing it.</summary>
    private sealed class TestNavigationManager : NavigationManager
    {
        public TestNavigationManager(string uri)
        {
            var absolute = new Uri(uri);
            Initialize(absolute.GetLeftPart(UriPartial.Authority) + "/", uri);
        }

        public List<(string Uri, bool ForceLoad)> Navigations { get; } = [];

        protected override void NavigateToCore(string uri, NavigationOptions options) =>
            Navigations.Add((uri, options.ForceLoad));
    }
}
