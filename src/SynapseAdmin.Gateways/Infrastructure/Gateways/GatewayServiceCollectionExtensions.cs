using Microsoft.Extensions.DependencyInjection;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Interfaces.Gateways;

namespace SynapseAdmin.Infrastructure.Gateways;

/// <summary>Registers the gateway's services; the only registration an app needs to reach a homeserver.</summary>
public static class GatewayServiceCollectionExtensions
{
    /// <summary>
    /// Registers the memory cache (unless one is registered already), <paramref name="policy"/> as the
    /// <see cref="IHomeserverDestinationPolicy"/> singleton, <see cref="IHomeserverDiscoveryClient"/> as a singleton and
    /// <see cref="IMatrixAuthGateway"/> as a scoped service. Needs an <see cref="Microsoft.Extensions.Logging.ILogger{T}"/>
    /// registration (<c>AddLogging()</c>) and no ASP.NET Core host.
    /// </summary>
    /// <remarks>
    /// The policy decides which homeservers the gateway may contact; the gateway has none of its own. The scoped
    /// <see cref="IMatrixAuthGateway"/> keeps one set of authenticated gateways per scope (a Blazor circuit). Without scope
    /// validation, a consumer without scopes may resolve it from the root provider, where it then lives as long as the
    /// provider. Without DI, <see cref="HomeserverDiscoveryClient"/> and <see cref="MatrixAuthGateway"/> can be built with
    /// their public constructors.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="policy">The app's destination policy; the instance is registered as it is.</param>
    /// <returns><paramref name="services"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="policy"/> is <c>null</c>.</exception>
    public static IServiceCollection AddMatrixGateways(this IServiceCollection services, IHomeserverDestinationPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(policy);

        services.AddMemoryCache();
        services.AddSingleton(policy);
        services.AddSingleton<IHomeserverDiscoveryClient, HomeserverDiscoveryClient>();
        services.AddScoped<IMatrixAuthGateway, MatrixAuthGateway>();

        return services;
    }
}
