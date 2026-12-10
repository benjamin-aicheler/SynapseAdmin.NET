using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;
using SynapseAdmin.Gateways.Interfaces;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Services;
using SynapseAdmin.Tests.Components;
using SynapseAdmin.Tests.TestSupport;
using SynapseAdmin.TestSupport;
using Xunit;

namespace SynapseAdmin.Tests;

/// <summary>
/// The session-restore and sign-out paths of <see cref="MatrixAuthenticationStateProvider"/> (#693): what it keeps in
/// <see cref="ProtectedLocalStorage"/>, which state it caches and announces, and what it logs when storage fails.
/// <see cref="AuthenticationStateFactoryTests"/> covers the authenticated state itself.
/// </summary>
public sealed class MatrixAuthenticationStateProviderTests
{
    private const string HomeserverKey = "matrix_homeserver";
    private const string TokenKey = "matrix_access_token";
    private const string UserId = "@alice:example.com";

    private const string CookieMissingTemplate =
        "Blazor session restored for user {UserId}, but authentication cookie is missing. Synchronization will be handled by UI components.";

    private readonly FakeLocalStorageJsRuntime _js = new();
    private readonly ProtectedLocalStorage _storage;
    private readonly RecordingLogger<MatrixAuthenticationStateProvider> _logger = new();
    private readonly IMatrixGateway _gateway = Stub.Create<IMatrixGateway>(s => s
        .On("get_UserId", _ => UserId)
        .On("get_Username", _ => "alice")
        .On("get_HomeserverUrl", _ => "https://matrix.example.com")
        .On("get_AccessToken", _ => "syt_token"));

    private OperationResult _restoreResult = OperationResult.Ok();
    private bool _loggedIn = true;
    private bool _hasGateway = true;
    private Exception? _restoreError;

    public MatrixAuthenticationStateProviderTests()
    {
        _storage = new ProtectedLocalStorage(_js, new EphemeralDataProtectionProvider());
    }

    // ---- GetAuthenticationStateAsync ------------------------------------------------------------------------------

    public static TheoryData<string> FailedRestores => ["failure", "not logged in", "no gateway"];

    /// <summary>A stored session that can't be restored is removed, so the next visit doesn't try it again.</summary>
    [Theory]
    [MemberData(nameof(FailedRestores))]
    public async Task StoredSessionThatFailsToRestore_DeletesBothKeys_AndIsAnonymous(string failure)
    {
        await StoreSessionAsync();
        _restoreResult = failure == "failure" ? OperationResult.Failure("restore failed") : OperationResult.Ok();
        _loggedIn = failure != "not logged in";
        _hasGateway = failure != "no gateway";
        var provider = CreateProvider(out var session);

        var state = await provider.GetAuthenticationStateAsync();

        AssertAnonymous(state);
        Assert.Empty(_js.Keys);
        // The stored values, without force: a session this circuit already holds is kept.
        Assert.Equal(["https://stored.example.com", "syt_stored", false], session.CallsTo(nameof(IMatrixSessionService.RestoreSessionAsync)).Single());
        // The anonymous state is cached: a second read neither restores nor reads storage again.
        Assert.Same(state, await provider.GetAuthenticationStateAsync());
        Assert.Single(session.CallsTo(nameof(IMatrixSessionService.RestoreSessionAsync)));
    }

    /// <summary>Without both stored values nothing is restored, and what is stored stays.</summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task IncompleteStoredSession_IsNotRestored(bool storeHomeserver, bool storeToken)
    {
        if (storeHomeserver) await _storage.SetAsync(HomeserverKey, "https://stored.example.com");
        if (storeToken) await _storage.SetAsync(TokenKey, "syt_stored");
        var keys = _js.Keys.ToArray();
        var provider = CreateProvider(out var session);

        AssertAnonymous(await provider.GetAuthenticationStateAsync());

        Assert.Empty(session.CallsTo(nameof(IMatrixSessionService.RestoreSessionAsync)));
        Assert.Equal(keys, _js.Keys);
    }

    /// <summary>
    /// A circuit that restores its session without the authentication cookie is still signed in; the UI syncs the
    /// cookie later, and the provider only logs it.
    /// </summary>
    [Theory]
    [InlineData("no http context")]
    [InlineData("anonymous request")]
    public async Task RestoredSessionWithoutCookie_IsAuthenticated_AndLogsIt(string context)
    {
        await StoreSessionAsync();
        var accessor = new HttpContextAccessor { HttpContext = context == "no http context" ? null : new DefaultHttpContext() };
        var provider = CreateProvider(out _, accessor);

        var state = await provider.GetAuthenticationStateAsync();

        Assert.True(state.User.Identity!.IsAuthenticated);
        Assert.Equal(UserId, state.User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Equal(CookieMissingTemplate, entry.Template);
        Assert.Equal(UserId, entry.Arguments["UserId"]);
        Assert.Equal(2, _js.Keys.Count);
    }

    [Fact]
    public async Task RestoredSessionWithCookie_IsAuthenticated_AndLogsNothing()
    {
        await StoreSessionAsync();
        var cookieUser = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, UserId)], "Cookies"));
        var provider = CreateProvider(out _, new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = cookieUser } });

        Assert.True((await provider.GetAuthenticationStateAsync()).User.Identity!.IsAuthenticated);
        Assert.Empty(_logger.Entries);
    }

    public static TheoryData<Exception> UnavailableStorageErrors =>
    [
        new InvalidOperationException("JavaScript interop calls cannot be issued during prerendering."),
        new JSException("localStorage is not available"),
    ];

    /// <summary>Storage that JS can't reach yet (prerendering) gives an anonymous state, logged at Debug only.</summary>
    [Theory]
    [MemberData(nameof(UnavailableStorageErrors))]
    public async Task UnavailableStorage_IsLoggedAtDebug_AndIsAnonymous(Exception error)
    {
        _js.ReadError = error;
        var provider = CreateProvider(out var session);

        AssertAnonymous(await provider.GetAuthenticationStateAsync());

        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Debug, entry.Level);
        Assert.Equal("Failed to read from local storage during prerendering.", entry.Template);
        Assert.Same(error, entry.Exception);
        Assert.Empty(session.CallsTo(nameof(IMatrixSessionService.RestoreSessionAsync)));
    }

    /// <summary>Any other failure while restoring is an error in the log, and the circuit stays anonymous.</summary>
    [Fact]
    public async Task UnexpectedRestoreFailure_IsLoggedAtError_AndIsAnonymous()
    {
        await StoreSessionAsync();
        _restoreError = new HttpRequestException("connection refused");
        var provider = CreateProvider(out _);

        AssertAnonymous(await provider.GetAuthenticationStateAsync());

        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Equal("Unexpected error during GetAuthenticationStateAsync", entry.Template);
        Assert.Same(_restoreError, entry.Exception);
        // The stored session stays: a homeserver that is down now may answer on the next visit.
        Assert.Equal(2, _js.Keys.Count);
    }

    // ---- LogoutAsync ----------------------------------------------------------------------------------------------

    /// <summary>
    /// Logout ends the session, clears both stored values, caches and announces an anonymous state, and navigates
    /// nowhere without a <see cref="NavigationManager"/>.
    /// </summary>
    [Fact]
    public async Task Logout_EndsSessionClearsStorage_AndAnnouncesAnonymousState()
    {
        var provider = CreateProvider(out var session);
        Assert.True((await provider.LoginWithTokenAsync("https://matrix.example.com", "syt_token")).Success);
        Assert.Equal(2, _js.Keys.Count);
        Task<AuthenticationState>? announced = null;
        provider.AuthenticationStateChanged += task => announced = task;

        await provider.LogoutAsync();

        Assert.Single(session.CallsTo(nameof(IMatrixSessionService.Logout)));
        Assert.Empty(_js.Keys);
        Assert.NotNull(announced);
        var state = await announced;
        AssertAnonymous(state);
        Assert.Same(state, await provider.GetAuthenticationStateAsync());
        Assert.Empty(session.CallsTo(nameof(IMatrixSessionService.RestoreSessionAsync)));
        Assert.Empty(_logger.Entries);
    }

    /// <summary>Storage that can't be cleared is a warning in the log; the logout and the navigation still happen.</summary>
    [Fact]
    public async Task Logout_StorageFailure_IsLoggedAtWarning_AndLogoutCompletes()
    {
        var provider = CreateProvider(out var session);
        Assert.True((await provider.LoginWithTokenAsync("https://matrix.example.com", "syt_token")).Success);
        _js.RemoveError = new JSException("circuit has no browser");
        Task<AuthenticationState>? announced = null;
        provider.AuthenticationStateChanged += task => announced = task;
        var navigation = new RecordingNavigationManager();

        await provider.LogoutAsync(navigation);

        Assert.Single(session.CallsTo(nameof(IMatrixSessionService.Logout)));
        var entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Equal("Failed to clear local storage during logout.", entry.Template);
        Assert.Same(_js.RemoveError, entry.Exception);
        Assert.NotNull(announced);
        AssertAnonymous(await announced);
        Assert.Equal([("/Auth/SignOutAction", true)], navigation.Navigations);
    }

    /// <summary>With a <see cref="NavigationManager"/>, logout reloads the page at the sign-out action to drop the cookie.</summary>
    [Fact]
    public async Task Logout_WithNavigation_ForceLoadsSignOutAction()
    {
        var provider = CreateProvider(out _);
        var navigation = new RecordingNavigationManager();

        await provider.LogoutAsync(navigation);

        Assert.Equal([("/Auth/SignOutAction", true)], navigation.Navigations);
    }

    // ---- Helpers --------------------------------------------------------------------------------------------------

    private async Task StoreSessionAsync()
    {
        await _storage.SetAsync(HomeserverKey, "https://stored.example.com");
        await _storage.SetAsync(TokenKey, "syt_stored");
    }

    private MatrixAuthenticationStateProvider CreateProvider(out Stub session, IHttpContextAccessor? accessor = null)
    {
        var sessionService = Stub.Create<IMatrixSessionService>(out session);
        session
            .On("get_Gateway", _ => _hasGateway ? _gateway : null)
            .On("get_IsLoggedIn", _ => _loggedIn)
            .On(nameof(IMatrixSessionService.LoginWithTokenAsync), _ => Task.FromResult(OperationResult.Ok()))
            .On(nameof(IMatrixSessionService.RestoreSessionAsync), _ =>
                _restoreError is null ? Task.FromResult(_restoreResult) : Task.FromException<OperationResult>(_restoreError));
        return new MatrixAuthenticationStateProvider(_storage, sessionService, accessor ?? new HttpContextAccessor(), _logger);
    }

    private static void AssertAnonymous(AuthenticationState state)
    {
        Assert.False(state.User.Identity!.IsAuthenticated);
        Assert.Empty(state.User.Claims);
    }

    /// <summary>Records each navigation's URI and whether it forces a full page load.</summary>
    private sealed class RecordingNavigationManager : NavigationManager
    {
        public RecordingNavigationManager() => Initialize("https://admin.example.com/", "https://admin.example.com/users");

        public List<(string Uri, bool ForceLoad)> Navigations { get; } = [];

        protected override void NavigateToCore(string uri, NavigationOptions options) => Navigations.Add((uri, options.ForceLoad));
    }
}
