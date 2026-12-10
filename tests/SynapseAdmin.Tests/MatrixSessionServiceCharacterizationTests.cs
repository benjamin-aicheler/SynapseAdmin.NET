using Microsoft.Extensions.Logging;
using SynapseAdmin.Gateways.Infrastructure;
using SynapseAdmin.Gateways.Interfaces;
using SynapseAdmin.Gateways.Models;
using SynapseAdmin.Gateways.Models.Responses;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Services;
using SynapseAdmin.Tests.Components;
using SynapseAdmin.Tests.TestSupport;
using SynapseAdmin.TestSupport;
using Xunit;

namespace SynapseAdmin.Tests;

/// <summary>
/// Characterization of <see cref="MatrixSessionService"/> (#689): the result, session and logging contract of the password
/// and token logins, the session restore, the server version and the logout. The throttling itself (bucket keys under
/// concurrency, circuit IPs) and the homeserver's own rate limit are covered by <see cref="SecurityInfrastructureTests"/>;
/// here the rate limiter is a stub, so the tests show which bucket each call asks for and when it is reset.
/// </summary>
public sealed class MatrixSessionServiceCharacterizationTests
{
    // The line breaks prove that every log call sanitizes the untrusted strings.
    private const string Homeserver = "https://hs.exa\nmple";
    private const string SanitizedHomeserver = "https://hs.exa mple";
    private const string Username = "ali\nce";
    private const string SanitizedUsername = "ali ce";
    private const string Password = "S3cret";
    private const string AccessToken = "syt_token";
    private const string ClientIp = "192.0.2.7";
    private const string PasswordBucket = "https://hs.exa\nmple|ali\nce";
    private const string UserId = "@ali\nce:example.com";
    private const string SanitizedUserId = "@ali ce:example.com";

    /// <summary>
    /// One of the two logins: how to call it, the step whose failure is a failed login, the rate-limit bucket it uses, and
    /// its log templates and arguments.
    /// </summary>
    private sealed record Login(
        Func<MatrixSessionService, Task<OperationResult>> Invoke,
        string FailingStep,
        object?[] Bucket,
        string RateLimitTemplate,
        Dictionary<string, object?> RateLimitArguments,
        string SuccessTemplate,
        Dictionary<string, object?> SuccessArguments,
        string PolicyTemplate,
        string ErrorTemplate,
        Dictionary<string, object?> ErrorArguments);

    private static readonly Dictionary<string, Login> Logins = new()
    {
        ["Password"] = new(
            s => s.LoginAsync(Homeserver, Username, Password),
            "LoginAsync",
            [ClientIp, PasswordBucket],
            "Login rate limit exceeded for user {Username} on {Homeserver} from IP {ClientIp}",
            new() { ["Username"] = SanitizedUsername, ["Homeserver"] = SanitizedHomeserver, ["ClientIp"] = ClientIp },
            "User {Username} successfully logged into {Homeserver}",
            new() { ["Username"] = SanitizedUsername, ["Homeserver"] = SanitizedHomeserver },
            "Login to {Homeserver} refused by homeserver destination policy: {Reason}",
            "Login failed for user {Username} on {Homeserver}",
            new() { ["Username"] = SanitizedUsername, ["Homeserver"] = SanitizedHomeserver }),
        // Token logins are throttled per client only (#368).
        ["Token"] = new(
            s => s.LoginWithTokenAsync(Homeserver, AccessToken),
            "GetAuthenticatedAsync",
            [ClientIp, null],
            "Token login rate limit exceeded on {Homeserver} from IP {ClientIp}",
            new() { ["Homeserver"] = SanitizedHomeserver, ["ClientIp"] = ClientIp },
            "Session successfully logged in via token for user {UserId} on {Homeserver}",
            new() { ["UserId"] = SanitizedUserId, ["Homeserver"] = SanitizedHomeserver },
            "Token login to {Homeserver} refused by homeserver destination policy: {Reason}",
            "Login with token failed for {Homeserver}",
            new() { ["Homeserver"] = SanitizedHomeserver }),
    };

    public static TheoryData<string> AllLogins => new(Logins.Keys);

    private readonly RecordingLogger<MatrixSessionService> _logger = new();

    private static IMatrixGateway Gateway(
        string accessToken = AccessToken,
        bool supportsAdminApi = true,
        string serverVersion = "1.165.0",
        Action<Stub>? configure = null) =>
        Stub.Create<IMatrixGateway>(s =>
        {
            s.On("get_UserId", _ => UserId);
            s.On("get_HomeserverUrl", _ => Homeserver);
            s.On("get_ServerName", _ => "exa\nmple.com");
            s.On("get_AccessToken", _ => accessToken);
            s.On("get_SupportsAdminApi", _ => supportsAdminApi);
            s.On("get_ServerVersion", _ => serverVersion);
            configure?.Invoke(s);
        });

    /// <summary>An auth gateway whose password login returns <see cref="AccessToken"/> and which authenticates as <paramref name="gateway"/>.</summary>
    private static IMatrixAuthGateway AuthGateway(IMatrixGateway gateway, out Stub stub)
    {
        var auth = Stub.Create<IMatrixAuthGateway>(out stub);
        stub.On("LoginAsync", _ => Task.FromResult(new AccessTokenResponse { AccessToken = AccessToken }));
        stub.On("GetAuthenticatedAsync", _ => Task.FromResult(gateway));
        return auth;
    }

    private static ILoginRateLimiter RateLimiter(out Stub stub, bool allow = true)
    {
        var limiter = Stub.Create<ILoginRateLimiter>(out stub);
        stub.On("TryAcquire", _ => allow);
        return limiter;
    }

    /// <summary>Asserts the calls in order, each with its arguments compared element by element.</summary>
    private static void AssertCalls(IEnumerable<(string Method, object?[] Args)> actual, params (string Method, object?[] Args)[] expected)
    {
        var calls = actual.ToList();
        Assert.Equal(expected.Select(e => e.Method), calls.Select(c => c.Method));
        for (var i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].Args, calls[i].Args);
        }
    }

    private MatrixSessionService CreateService(IMatrixAuthGateway auth, ILoginRateLimiter limiter, string? clientIp = ClientIp) =>
        new(auth, limiter, Stub.Create<IClientIdentityProvider>(s => s.On("GetClientIp", _ => clientIp)), _logger, new KeyLocalizer());

    /// <summary>
    /// A service already signed in with <paramref name="existing"/> through a restore, which leaves one <c>Debug</c> log
    /// entry and two auth gateway calls and never touches the rate limiter.
    /// </summary>
    private async Task<(MatrixSessionService Service, Stub Auth, Stub Limiter)> SignedInServiceAsync(IMatrixGateway existing)
    {
        var auth = AuthGateway(existing, out var authStub);
        var service = CreateService(auth, RateLimiter(out var limiterStub));
        Assert.True((await service.RestoreSessionAsync(Homeserver, AccessToken)).Success);
        Assert.Same(existing, service.Gateway);
        return (service, authStub, limiterStub);
    }

    // ---- Password and token login ---------------------------------------------------------------------------------

    [Fact]
    public async Task PasswordLogin_Success_ResolvesLogsInAndAuthenticatesWithTheReturnedToken()
    {
        var gateway = Gateway();
        var service = CreateService(AuthGateway(gateway, out var auth), RateLimiter(out _));

        await service.LoginAsync(Homeserver, Username, Password);

        AssertCalls(auth.Calls,
            ("ResolveHomeserverAsync", [Homeserver, CancellationToken.None]),
            ("LoginAsync", [Homeserver, Username, Password, CancellationToken.None]),
            ("GetAuthenticatedAsync", [Homeserver, AccessToken, CancellationToken.None]));
    }

    [Fact]
    public async Task TokenLogin_Success_ResolvesAndAuthenticatesWithTheGivenToken()
    {
        var gateway = Gateway();
        var service = CreateService(AuthGateway(gateway, out var auth), RateLimiter(out _));

        await service.LoginWithTokenAsync(Homeserver, AccessToken);

        AssertCalls(auth.Calls,
            ("ResolveHomeserverAsync", [Homeserver, CancellationToken.None]),
            ("GetAuthenticatedAsync", [Homeserver, AccessToken, CancellationToken.None]));
    }

    /// <summary>The password bucket is the homeserver and the account, trimmed and in lower case, so they can't be varied to escape it.</summary>
    [Fact]
    public async Task PasswordLogin_BucketIgnoresCaseAndSurroundingWhitespace()
    {
        var service = CreateService(AuthGateway(Gateway(), out _), RateLimiter(out var limiter));

        await service.LoginAsync(" HTTPS://HS.Example.COM ", "  Admin ", Password);

        Assert.Equal(new object?[] { ClientIp, "https://hs.example.com|admin" }, Assert.Single(limiter.CallsTo("TryAcquire")));
    }

    [Theory, MemberData(nameof(AllLogins))]
    public async Task Login_Success_SetsTheGateway_ResetsTheBucket_AndLogsInformation(string name)
    {
        var login = Logins[name];
        var gateway = Gateway();
        var service = CreateService(AuthGateway(gateway, out _), RateLimiter(out var limiter));

        var result = await login.Invoke(service);

        ResultAssert.Success(result, "LoginSuccessful");
        Assert.Same(gateway, service.Gateway);
        Assert.True(service.IsLoggedIn);
        AssertCalls(limiter.Calls, ("TryAcquire", login.Bucket), ("ResetAttempts", login.Bucket));
        var entry = Assert.Single(_logger.Entries);
        Assert.Equal((LogLevel.Information, login.SuccessTemplate), (entry.Level, entry.Template));
        Assert.Equal(login.SuccessArguments, entry.Arguments);
    }

    [Theory, MemberData(nameof(AllLogins))]
    public async Task Login_RateLimited_FailsWithoutContactingTheHomeserver(string name)
    {
        var login = Logins[name];
        var service = CreateService(AuthGateway(Gateway(), out var auth), RateLimiter(out var limiter, allow: false));

        var result = await login.Invoke(service);

        ResultAssert.Failure(result, "TooManyLoginAttempts");
        Assert.Empty(auth.Calls);
        Assert.Equal(login.Bucket, Assert.Single(limiter.Calls).Args);
        Assert.False(service.IsLoggedIn);
        var entry = Assert.Single(_logger.Entries);
        Assert.Equal((LogLevel.Warning, login.RateLimitTemplate), (entry.Level, entry.Template));
        Assert.Equal(login.RateLimitArguments, entry.Arguments);
    }

    /// <summary>Without a client IP, the login is throttled in the shared bucket of all such clients, with a warning.</summary>
    [Theory, MemberData(nameof(AllLogins))]
    public async Task Login_WithoutClientIp_UsesTheSharedBucket_AndWarns(string name)
    {
        var login = Logins[name];
        var service = CreateService(AuthGateway(Gateway(), out _), RateLimiter(out var limiter), clientIp: null);

        await login.Invoke(service);

        Assert.Equal(new[] { null, login.Bucket[1] }, Assert.Single(limiter.CallsTo("TryAcquire")));
        var first = _logger.Entries[0];
        Assert.Equal(
            (LogLevel.Warning, "Client IP could not be determined for a login attempt; throttling falls back to a shared bucket."),
            (first.Level, first.Template));
    }

    /// <summary>A failed login, while switching accounts for example, keeps the current session (#395).</summary>
    [Theory, MemberData(nameof(AllLogins))]
    public async Task Login_Fails_KeepsTheExistingSession_AndLogsTheError(string name)
    {
        var login = Logins[name];
        var existing = Gateway();
        var (service, auth, limiter) = await SignedInServiceAsync(existing);
        var error = new InvalidOperationException("wrong password");
        auth.Fault(login.FailingStep, error);

        var result = await login.Invoke(service);

        ResultAssert.Failure(result, "LoginFailed");
        Assert.Same(existing, service.Gateway);
        Assert.Empty(limiter.CallsTo("ResetAttempts"));
        var entry = Assert.Single(_logger.Entries, e => e.Level != LogLevel.Debug);
        Assert.Equal((LogLevel.Error, login.ErrorTemplate), (entry.Level, entry.Template));
        Assert.Equal(login.ErrorArguments, entry.Arguments);
        Assert.Same(error, entry.Exception);
    }

    /// <summary>
    /// A homeserver the destination policy refuses is reported as the localized <c>HomeserverNotAllowed</c>, never with
    /// the exception's text, which goes only to the log. The current session stays.
    /// </summary>
    [Theory, MemberData(nameof(AllLogins))]
    public async Task Login_RefusedByThePolicy_ReportsHomeserverNotAllowed_AndKeepsTheSession(string name)
    {
        var login = Logins[name];
        var existing = Gateway();
        var (service, auth, limiter) = await SignedInServiceAsync(existing);
        auth.Fault("ResolveHomeserverAsync", new HomeserverNotAllowedException("10.0.0.1 is an internal\naddress"));

        var result = await login.Invoke(service);

        ResultAssert.Failure(result, "HomeserverNotAllowed");
        Assert.Same(existing, service.Gateway);
        Assert.Empty(limiter.CallsTo("ResetAttempts"));
        var entry = Assert.Single(_logger.Entries, e => e.Level != LogLevel.Debug);
        Assert.Equal((LogLevel.Warning, login.PolicyTemplate), (entry.Level, entry.Template));
        Assert.Equal(
            new Dictionary<string, object?> { ["Homeserver"] = SanitizedHomeserver, ["Reason"] = "10.0.0.1 is an internal address" },
            entry.Arguments);
        Assert.Null(entry.Exception);
    }

    [Theory, MemberData(nameof(AllLogins))]
    public async Task Login_Cancelled_ReturnsSilentCancellation_AndKeepsTheSession(string name)
    {
        var login = Logins[name];
        var existing = Gateway();
        var (service, auth, limiter) = await SignedInServiceAsync(existing);
        auth.Fault(login.FailingStep, new TaskCanceledException());

        var result = await login.Invoke(service);

        ResultAssert.Cancelled(result);
        Assert.Same(existing, service.Gateway);
        Assert.Empty(limiter.CallsTo("ResetAttempts"));
        Assert.DoesNotContain(_logger.Entries, e => e.Level != LogLevel.Debug);
    }

    // ---- Session restore -----------------------------------------------------------------------------------------

    /// <summary>Restoring is not a login attempt: it is never throttled and resets no bucket.</summary>
    [Fact]
    public async Task Restore_Success_SetsTheGateway_WithoutTheRateLimiter_AndLogsDebug()
    {
        var gateway = Gateway();
        var service = CreateService(AuthGateway(gateway, out var auth), RateLimiter(out var limiter));

        var result = await service.RestoreSessionAsync(Homeserver, AccessToken);

        ResultAssert.Success(result, "");
        Assert.Same(gateway, service.Gateway);
        AssertCalls(auth.Calls,
            ("ResolveHomeserverAsync", [Homeserver, CancellationToken.None]),
            ("GetAuthenticatedAsync", [Homeserver, AccessToken, CancellationToken.None]));
        Assert.Empty(limiter.Calls);
        var entry = Assert.Single(_logger.Entries);
        Assert.Equal((LogLevel.Debug, "Session successfully restored for user {UserId} on {Homeserver}"), (entry.Level, entry.Template));
        Assert.Equal(new Dictionary<string, object?> { ["UserId"] = SanitizedUserId, ["Homeserver"] = SanitizedHomeserver }, entry.Arguments);
    }

    /// <summary>The session that is already active for this homeserver and token is kept without asking the homeserver.</summary>
    [Fact]
    public async Task Restore_SameSessionAlreadyActive_ReturnsOkWithoutAnyCall()
    {
        var existing = Gateway();
        var (service, auth, _) = await SignedInServiceAsync(existing);
        var callsBefore = auth.Calls.Count;

        var result = await service.RestoreSessionAsync(Homeserver, AccessToken);

        ResultAssert.Success(result, "");
        Assert.Same(existing, service.Gateway);
        Assert.Equal(callsBefore, auth.Calls.Count);
    }

    [Theory]
    [InlineData(true, AccessToken)]
    [InlineData(false, "syt_other")]
    public async Task Restore_ForcedOrAnotherToken_AuthenticatesAgain(bool force, string token)
    {
        var (service, auth, _) = await SignedInServiceAsync(Gateway());
        var replacement = Gateway(accessToken: token);
        auth.On("GetAuthenticatedAsync", _ => Task.FromResult(replacement));
        var callsBefore = auth.Calls.Count;

        var result = await service.RestoreSessionAsync(Homeserver, token, force);

        Assert.True(result.Success);
        Assert.Same(replacement, service.Gateway);
        Assert.Equal(
            new[] { "ResolveHomeserverAsync", "GetAuthenticatedAsync" },
            auth.Calls.Skip(callsBefore).Select(c => c.Method));
    }

    /// <summary>Restoring replaces the session, so every failed restore, cancelled ones included, leaves none (#395).</summary>
    [Theory]
    [InlineData("cancelled")]
    [InlineData("refused")]
    [InlineData("failed")]
    public async Task Restore_Fails_ClearsTheSession(string kind)
    {
        var (service, auth, _) = await SignedInServiceAsync(Gateway());
        var refusal = new HomeserverNotAllowedException("10.0.0.1 is an internal\naddress");
        var failure = new InvalidOperationException("revoked");
        auth.Fault("GetAuthenticatedAsync", kind switch
        {
            "cancelled" => new TaskCanceledException(),
            "refused" => refusal,
            _ => failure,
        });
        var logsBefore = _logger.Entries.Count;

        var result = await service.RestoreSessionAsync(Homeserver, "syt_revoked");

        Assert.Null(service.Gateway);
        Assert.False(service.IsLoggedIn);
        var logs = _logger.Entries.Skip(logsBefore).ToList();
        switch (kind)
        {
            case "cancelled":
                ResultAssert.Cancelled(result);
                Assert.Empty(logs);
                break;
            case "refused":
                ResultAssert.Failure(result, "HomeserverNotAllowed");
                var refused = Assert.Single(logs);
                Assert.Equal(
                    (LogLevel.Warning, "Session restore for {Homeserver} refused by homeserver destination policy: {Reason}"),
                    (refused.Level, refused.Template));
                Assert.Equal(
                    new Dictionary<string, object?> { ["Homeserver"] = SanitizedHomeserver, ["Reason"] = "10.0.0.1 is an internal address" },
                    refused.Arguments);
                break;
            default:
                ResultAssert.Failure(result, "LoginFailed");
                var failed = Assert.Single(logs);
                Assert.Equal((LogLevel.Warning, "Failed to restore session for {Homeserver}"), (failed.Level, failed.Template));
                Assert.Equal(new Dictionary<string, object?> { ["Homeserver"] = SanitizedHomeserver }, failed.Arguments);
                Assert.Same(failure, failed.Exception);
                break;
        }
    }

    // ---- Server version ------------------------------------------------------------------------------------------

    [Fact]
    public async Task ServerVersion_WithoutSession_IsNull()
    {
        var service = CreateService(Stub.Create<IMatrixAuthGateway>(), RateLimiter(out _));

        Assert.Null(await service.GetServerVersionAsync());
    }

    [Fact]
    public async Task ServerVersion_PrefersTheAdminApiVersion_AndForwardsTheToken()
    {
        var gateway = Gateway(configure: s => s.On("GetSynapseVersionAsync",
            _ => Task.FromResult<VersionResponse?>(new VersionResponse { ServerVersion = "1.165.0 (b=main)" })));
        var (service, _, _) = await SignedInServiceAsync(gateway);
        using var cts = new CancellationTokenSource();

        var version = await service.GetServerVersionAsync(cts.Token);

        Assert.Equal("1.165.0 (b=main)", version);
        Assert.Equal(new object?[] { cts.Token }, Assert.Single(((Stub)(object)gateway).CallsTo("GetSynapseVersionAsync")));
    }

    /// <summary>Without a version from the admin API, the version from discovery is shown, unless discovery found none.</summary>
    [Theory]
    [InlineData("empty", "1.164.0", "1.164.0")]
    [InlineData("null", "1.164.0", "1.164.0")]
    [InlineData("noAdminApi", "1.164.0", "1.164.0")]
    [InlineData("empty", GatewayConstants.UnknownVersion, null)]
    [InlineData("noAdminApi", GatewayConstants.UnknownVersion, null)]
    public async Task ServerVersion_FallsBackToTheDiscoveredVersion(string adminAnswer, string discovered, string? expected)
    {
        var gateway = Gateway(
            supportsAdminApi: adminAnswer != "noAdminApi",
            serverVersion: discovered,
            configure: s => s.On("GetSynapseVersionAsync", _ => Task.FromResult<VersionResponse?>(
                adminAnswer == "empty" ? new VersionResponse { ServerVersion = "" } : null)));
        var (service, _, _) = await SignedInServiceAsync(gateway);

        Assert.Equal(expected, await service.GetServerVersionAsync());
        Assert.Equal(adminAnswer == "noAdminApi" ? 0 : 1, ((Stub)(object)gateway).CallsTo("GetSynapseVersionAsync").Count);
    }

    [Fact]
    public async Task ServerVersion_AdminApiFails_LogsAWarning_AndFallsBack()
    {
        var error = new InvalidOperationException("boom");
        var gateway = Gateway(serverVersion: "1.164.0", configure: s => s.Fault("GetSynapseVersionAsync", error));
        var (service, _, _) = await SignedInServiceAsync(gateway);
        var logsBefore = _logger.Entries.Count;

        Assert.Equal("1.164.0", await service.GetServerVersionAsync());

        var entry = Assert.Single(_logger.Entries.Skip(logsBefore));
        Assert.Equal((LogLevel.Warning, "Failed to retrieve Synapse server version via admin API"), (entry.Level, entry.Template));
        Assert.Same(error, entry.Exception);
    }

    [Fact]
    public async Task ServerVersion_Cancelled_Throws()
    {
        var gateway = Gateway(configure: s => s.Fault("GetSynapseVersionAsync", new TaskCanceledException()));
        var (service, _, _) = await SignedInServiceAsync(gateway);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetServerVersionAsync());
    }

    // ---- Logout --------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Logout_ClearsTheSession_AndLogsWhoLeft()
    {
        var (service, _, _) = await SignedInServiceAsync(Gateway());
        var logsBefore = _logger.Entries.Count;

        service.Logout();

        Assert.Null(service.Gateway);
        Assert.False(service.IsLoggedIn);
        var entry = Assert.Single(_logger.Entries.Skip(logsBefore));
        Assert.Equal((LogLevel.Information, "User {UserId} logged out from {Homeserver}"), (entry.Level, entry.Template));
        Assert.Equal(new Dictionary<string, object?> { ["UserId"] = SanitizedUserId, ["Homeserver"] = "exa mple.com" }, entry.Arguments);
    }

    [Fact]
    public void Logout_WithoutSession_LogsNothing()
    {
        var service = CreateService(Stub.Create<IMatrixAuthGateway>(), RateLimiter(out _));

        service.Logout();

        Assert.Null(service.Gateway);
        Assert.Empty(_logger.Entries);
    }
}
