using System.Net;

namespace SynapseAdmin.Gateways.Interfaces;

/// <summary>
/// Decides where the gateway may connect during discovery and login. The gateway has no policy of its own: the
/// application implements this interface and passes it to <see cref="Infrastructure.Gateways.HomeserverDiscoveryClient"/>.
/// </summary>
/// <remarks>
/// <see cref="Infrastructure.Gateways.HomeserverDiscoveryClient"/> calls <see cref="EnsureEntryAllowed"/> for the URL
/// the user enters, <see cref="EnsureHopAllowed"/> before every request (each <c>.well-known</c> lookup, delegated URL,
/// redirect target, federation probe and the login), and <see cref="IsAddressAllowed"/> for every address a host
/// resolves to, when it opens a connection. A refusal ends discovery or login before the next request, so the
/// credentials never reach a refused destination. Requests after login are not checked.
/// </remarks>
public interface IHomeserverDestinationPolicy
{
    /// <summary>
    /// Checks the homeserver URL the user entered, before any request.
    /// Throws <see cref="Models.HomeserverNotAllowedException"/> when refused.
    /// </summary>
    void EnsureEntryAllowed(Uri uri);

    /// <summary>
    /// Checks a URL the gateway is about to request: the entered homeserver's own endpoints, a URL reached through
    /// <c>.well-known</c> delegation or a redirect, and the login URL.
    /// Throws <see cref="Models.HomeserverNotAllowedException"/> when refused.
    /// </summary>
    void EnsureHopAllowed(Uri uri);

    /// <summary>
    /// Returns whether the gateway may connect to <paramref name="address"/>, one of the addresses
    /// <paramref name="host"/> resolved to, on <paramref name="port"/>. A single refused address refuses the host.
    /// </summary>
    bool IsAddressAllowed(string host, int port, IPAddress address);
}
