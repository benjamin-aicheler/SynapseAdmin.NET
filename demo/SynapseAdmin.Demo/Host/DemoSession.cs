using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Options;
using SynapseAdmin.Demo.Data;
using SynapseAdmin.Gateways.Interfaces;
using SynapseAdmin.Infrastructure.Security;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Models;
using SynapseAdmin.Services;

namespace SynapseAdmin.Demo.Host;

/// <summary>A session that is always signed in as the invented admin.</summary>
internal sealed class DemoSessionService(DemoMatrixGateway gateway) : IMatrixSessionService
{
    public IMatrixGateway? Gateway => gateway;
    public bool IsLoggedIn => true;
    public Task<OperationResult> LoginAsync(string homeserver, string username, string password) => Task.FromResult(OperationResult.Ok());
    public Task<OperationResult> LoginWithTokenAsync(string homeserver, string accessToken) => Task.FromResult(OperationResult.Ok());
    public Task<OperationResult> RestoreSessionAsync(string homeserver, string accessToken, bool force = false) => Task.FromResult(OperationResult.Ok());
    public Task<string?> GetServerVersionAsync(CancellationToken cancellationToken = default) => Task.FromResult<string?>(gateway.ServerVersion);
    public void Logout() { }
}

/// <summary>
/// Blazor's authentication state for the demo. It derives from the app's provider because <c>Program.cs</c> casts the
/// registered <see cref="AuthenticationStateProvider"/> to it.
/// </summary>
internal sealed class DemoAuthenticationStateProvider(
    ProtectedLocalStorage localStorage,
    IMatrixSessionService sessionService,
    IHttpContextAccessor httpContextAccessor,
    ILogger<MatrixAuthenticationStateProvider> logger)
    : MatrixAuthenticationStateProvider(localStorage, sessionService, httpContextAccessor, logger)
{
    public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
        Task.FromResult(new AuthenticationState(DemoPrincipal.Create()));
}

/// <summary>Signs in every HTTP request, so the cookie bridge never starts.</summary>
internal sealed class DemoAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Demo";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
        Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(DemoPrincipal.Create(), SchemeName)));
}

internal static class DemoPrincipal
{
    public static ClaimsPrincipal Create() => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, SampleData.AdminId),
        new Claim(ClaimTypes.Name, "admin"),
        new Claim(MatrixClaimTypes.Homeserver, SampleData.HomeserverUrl),
        new Claim(MatrixClaimTypes.AccessToken, SampleData.AccessToken)
    ], DemoAuthenticationHandler.SchemeName));
}
