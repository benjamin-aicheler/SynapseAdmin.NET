using System.Net;

namespace SynapseAdmin.TestSupport;

/// <summary>
/// Makes the test process connect to every host directly, whatever proxy the environment sets.
/// </summary>
/// <remarks>
/// The tests' fake homeservers listen on loopback (Kestrel, <see cref="LoopbackServer"/>). LibMatrix's
/// <c>MatrixHttpClient</c> uses a handler with the default proxy, which honors <c>HTTP_PROXY</c> /
/// <c>HTTPS_PROXY</c> and does not bypass loopback, so in an environment with such a proxy (a sandbox's egress
/// proxy) every request to a fake homeserver went through the proxy and failed. Each test project calls
/// <see cref="Apply"/> from a module initializer, before any handler sends its first request, which is when
/// <see cref="HttpClient.DefaultProxy"/> is read.
/// </remarks>
public static class DirectConnections
{
    public static void Apply() => HttpClient.DefaultProxy = new WebProxy();
}
