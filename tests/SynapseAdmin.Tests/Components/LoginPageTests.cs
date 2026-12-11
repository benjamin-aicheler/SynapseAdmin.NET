using System.Net;
using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MudBlazor;
using SynapseAdmin.Components.Pages;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Resources;
using Xunit;

namespace SynapseAdmin.Tests.Components;

/// <summary>
/// The login page (#694): its two login methods, the cookie handoff after a login, and how it reports failures. Login is
/// the documented exception to the snackbar rule: it redirects or shows an inline alert.
/// </summary>
public sealed class LoginPageTests : DetailPageTestBase
{
    private const string Homeserver = "https://matrix.example.com";

    private readonly Stub _auth;
    private readonly Stub _cookie;
    private readonly TaskCompletionSource<OperationResult> _login = Pending<OperationResult>();
    private OperationResult _cookieResult = OperationResult.Ok();

    public LoginPageTests()
    {
        Services.AddSingleton(Stub.Create<IMatrixAuthStateService>(out _auth));
        _auth
            .On(nameof(IMatrixAuthStateService.LoginAsync), _ => _login.Task)
            .On(nameof(IMatrixAuthStateService.LoginWithTokenAsync), _ => _login.Task)
            .On(nameof(IMatrixAuthStateService.GetAccessToken), _ => "syt_from_session")
            .On(nameof(IMatrixAuthStateService.GetUserId), _ => "@alice:example.com")
            .On(nameof(IMatrixAuthStateService.GetUsername), _ => "alice");
        Services.AddSingleton(Stub.Create<IAuthCookieService>(out _cookie));
        _cookie.On(nameof(IAuthCookieService.EstablishCookieSessionAsync), _ => Task.FromResult(_cookieResult));
    }

    private IStringLocalizer<SharedResources> L => Services.GetRequiredService<IStringLocalizer<SharedResources>>();
    private BunitNavigationManager Navigation => (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();

    // ---- Login methods --------------------------------------------------------------------------------------------

    /// <summary>The password tab shows username and password; the token tab replaces them with the token field.</summary>
    [Fact]
    public void Tabs_SwitchBetweenPasswordAndTokenFields()
    {
        var cut = Render<Login>();
        Assert.Equal(["text", "text", "password"], Inputs(cut).Select(i => i.GetAttribute("type")));
        Assert.Equal("https://matrix.org", Inputs(cut)[0].GetAttribute("value"));

        cut.FindAll(".mud-tab")[1].Click();

        cut.WaitForAssertion(() => Assert.Single(Inputs(cut), i => i.GetAttribute("placeholder") == "syt_..."));
        Assert.Equal(2, Inputs(cut).Count);

        cut.FindAll(".mud-tab")[0].Click();

        cut.WaitForAssertion(() => Assert.Equal(3, Inputs(cut).Count));
        Assert.Equal("@user:matrix.org", Inputs(cut)[1].GetAttribute("placeholder"));
    }

    /// <summary>A password login sends the typed values and hands the session's token, user ID and username to the cookie.</summary>
    [Fact]
    public async Task PasswordLogin_HandsSessionTokenToCookie_AndReloadsHome()
    {
        var cut = Render<Login>();
        Inputs(cut)[0].Change(Homeserver);
        Inputs(cut)[1].Change("alice");
        Inputs(cut)[2].Change("secret");
        _login.SetResult(OperationResult.Ok());

        await cut.Find("form").SubmitAsync().WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal([Homeserver, "alice", "secret"], _auth.CallsTo(nameof(IMatrixAuthStateService.LoginAsync)).Single());
        Assert.Empty(_auth.CallsTo(nameof(IMatrixAuthStateService.LoginWithTokenAsync)));
        Assert.Equal([Homeserver, "syt_from_session", "@alice:example.com", "alice"],
            _cookie.CallsTo(nameof(IAuthCookieService.EstablishCookieSessionAsync)).Single());
        AssertNavigatedTo("/");
    }

    /// <summary>A token login sends the typed token, and hands that token, not the session's, to the cookie.</summary>
    [Fact]
    public async Task TokenLogin_HandsTypedTokenToCookie_AndReloadsHome()
    {
        var cut = Render<Login>();
        cut.FindAll(".mud-tab")[1].Click();
        cut.WaitForAssertion(() => Assert.Equal(2, Inputs(cut).Count));
        Inputs(cut)[0].Change(Homeserver);
        Inputs(cut)[1].Change("syt_typed");
        _login.SetResult(OperationResult.Ok());

        await cut.Find("form").SubmitAsync().WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal([Homeserver, "syt_typed"], _auth.CallsTo(nameof(IMatrixAuthStateService.LoginWithTokenAsync)).Single());
        Assert.Empty(_auth.CallsTo(nameof(IMatrixAuthStateService.LoginAsync)));
        Assert.Empty(_auth.CallsTo(nameof(IMatrixAuthStateService.GetAccessToken)));
        Assert.Equal([Homeserver, "syt_typed", "@alice:example.com", "alice"],
            _cookie.CallsTo(nameof(IAuthCookieService.EstablishCookieSessionAsync)).Single());
        AssertNavigatedTo("/");
    }

    /// <summary>Missing fields stop the submit: the validation messages show, and nothing is sent.</summary>
    [Theory]
    [InlineData(false, new[] { "HomeserverUrlRequired", "UsernameRequired", "PasswordRequired" })]
    [InlineData(true, new[] { "HomeserverUrlRequired", "AccessTokenRequired" })]
    public async Task MissingFields_ShowValidationMessages_AndSendNothing(bool tokenTab, string[] keys)
    {
        var cut = Render<Login>();
        if (tokenTab)
        {
            cut.FindAll(".mud-tab")[1].Click();
            cut.WaitForAssertion(() => Assert.Equal(2, Inputs(cut).Count));
        }
        Inputs(cut)[0].Change("");

        await cut.Find("form").SubmitAsync().WaitAsync(TimeSpan.FromSeconds(10));

        var markup = WebUtility.HtmlDecode(cut.Markup);
        foreach (var key in keys) Assert.Contains(L[key].Value, markup);
        foreach (var other in new[] { "UsernameRequired", "PasswordRequired", "AccessTokenRequired" }.Except(keys))
        {
            Assert.DoesNotContain(L[other].Value, markup);
        }
        Assert.Empty(_auth.Calls);
        Assert.Empty(_cookie.Calls);
    }

    // ---- While logging in -----------------------------------------------------------------------------------------

    /// <summary>While the login runs, the button is disabled and says so, and an earlier error is gone.</summary>
    [Fact]
    public async Task WhileLoggingIn_ButtonIsDisabled_AndEarlierErrorIsCleared()
    {
        Navigation.NavigateTo("/login?Error=SessionBridgeFailed");
        var cut = Render<Login>();
        Assert.Single(cut.FindAll(".mud-alert-filled-error"));
        FillPasswordForm(cut);

        var submit = cut.Find("form").SubmitAsync();

        cut.WaitForAssertion(() => Assert.True(cut.Find("button[type=submit]").HasAttribute("disabled")));
        Assert.Contains(L["LoggingIn"].Value, WebUtility.HtmlDecode(cut.Find("button[type=submit]").TextContent));
        Assert.Empty(cut.FindAll(".mud-alert-filled-error"));

        _login.SetResult(Make<OperationResult>("cancelled"));
        await submit.WaitAsync(TimeSpan.FromSeconds(10));

        cut.WaitForAssertion(() => Assert.False(cut.Find("button[type=submit]").HasAttribute("disabled")));
        Assert.Contains(L["Login"].Value, WebUtility.HtmlDecode(cut.Find("button[type=submit]").TextContent));
    }

    // ---- Failures -------------------------------------------------------------------------------------------------

    /// <summary>A failed login shows its message inline, with its severity, and no snackbar; the form stays.</summary>
    [Theory]
    [InlineData(Severity.Error, "mud-alert-filled-error")]
    [InlineData(Severity.Warning, "mud-alert-filled-warning")]
    public async Task FailedLogin_ShowsInlineAlert_WithItsSeverity_AndNoSnackbar(Severity severity, string alertClass)
    {
        var cut = Render<Login>();
        FillPasswordForm(cut);
        _login.SetResult(OperationResult.Failure("Wrong password", severity));

        await cut.Find("form").SubmitAsync().WaitAsync(TimeSpan.FromSeconds(10));

        cut.WaitForAssertion(() => Assert.Equal("Wrong password", cut.Find("." + alertClass).TextContent.Trim()));
        Assert.Empty(_cookie.Calls);
        Assert.Empty(SnackbarStub.Calls);
        Assert.Empty(Navigation.History);
        Assert.False(cut.Find("button[type=submit]").HasAttribute("disabled"));
    }

    /// <summary>A cancelled (silent) login shows nothing and goes nowhere.</summary>
    [Fact]
    public async Task CancelledLogin_ShowsNothing()
    {
        var cut = Render<Login>();
        FillPasswordForm(cut);
        _login.SetResult(Make<OperationResult>("cancelled"));

        await cut.Find("form").SubmitAsync().WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Empty(cut.FindAll("[class*=mud-alert-filled]"));
        Assert.Empty(_cookie.Calls);
        Assert.Empty(SnackbarStub.Calls);
        Assert.Empty(Navigation.History);
    }

    /// <summary>
    /// A failed cookie handoff reloads the login page with <c>?Error=SessionBridgeFailed</c>; a silent one (the circuit
    /// went away) stays where it is.
    /// </summary>
    [Theory]
    [InlineData("failure", "/login?Error=SessionBridgeFailed")]
    [InlineData("cancelled", null)]
    public async Task FailedCookieHandoff_ReloadsLoginWithError_SilentOneStays(string kind, string? expected)
    {
        var cut = Render<Login>();
        FillPasswordForm(cut);
        _login.SetResult(OperationResult.Ok());
        _cookieResult = Make<OperationResult>(kind);

        await cut.Find("form").SubmitAsync().WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Single(_cookie.CallsTo(nameof(IAuthCookieService.EstablishCookieSessionAsync)));
        if (expected is null)
        {
            Assert.Empty(Navigation.History);
        }
        else
        {
            AssertNavigatedTo(expected);
        }
        Assert.Empty(cut.FindAll("[class*=mud-alert-filled]"));
        Assert.Empty(SnackbarStub.Calls);
    }

    /// <summary>The page shows the handoff error from its query, and ignores any other value.</summary>
    [Theory]
    [InlineData("SessionBridgeFailed", true)]
    [InlineData("SomethingElse", false)]
    [InlineData(null, false)]
    public void ErrorQuery_ShowsSessionBridgeError(string? error, bool shown)
    {
        Navigation.NavigateTo(error is null ? "/login" : $"/login?Error={error}");

        var cut = Render<Login>();

        var alerts = cut.FindAll(".mud-alert-filled-error");
        if (shown)
        {
            Assert.Equal(L["ErrorSessionBridgeFailed"].Value, WebUtility.HtmlDecode(Assert.Single(alerts).TextContent.Trim()));
        }
        else
        {
            Assert.Empty(alerts);
        }
    }

    // ---- Helpers --------------------------------------------------------------------------------------------------

    private static IReadOnlyList<IElement> Inputs(IRenderedComponent<Login> cut) => cut.FindAll("form input");

    private static void FillPasswordForm(IRenderedComponent<Login> cut)
    {
        Inputs(cut)[0].Change(Homeserver);
        Inputs(cut)[1].Change("alice");
        Inputs(cut)[2].Change("secret");
    }

    /// <summary>The only navigation: <paramref name="uri"/> with a full page load.</summary>
    private void AssertNavigatedTo(string uri)
    {
        var navigation = Assert.Single(Navigation.History);
        Assert.Equal(uri, navigation.Uri);
        Assert.True(navigation.Options.ForceLoad);
    }
}
