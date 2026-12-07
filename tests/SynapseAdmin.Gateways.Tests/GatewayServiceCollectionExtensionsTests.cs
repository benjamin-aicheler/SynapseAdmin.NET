using System.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using SynapseAdmin.Gateways.Infrastructure;
using SynapseAdmin.Interfaces;
using SynapseAdmin.Gateways.Interfaces;
using Xunit;

namespace SynapseAdmin.Tests;

/// <summary>
/// <see cref="GatewayServiceCollectionExtensions.AddMatrixGateways"/> in a plain <see cref="ServiceCollection"/>, without
/// an ASP.NET Core host (ADR 0007): the registrations and lifetimes the app used before it called the extension.
/// </summary>
public class GatewayServiceCollectionExtensionsTests
{
    [Fact]
    public void AddMatrixGateways_RegistersTheGatewaysWithTheirLifetimes()
    {
        var services = new ServiceCollection().AddMatrixGateways(new AllowAllPolicy());

        AssertRegistered<IHomeserverDestinationPolicy>(services, ServiceLifetime.Singleton);
        AssertRegistered<IHomeserverDiscoveryClient, HomeserverDiscoveryClient>(services, ServiceLifetime.Singleton);
        AssertRegistered<IMatrixAuthGateway, MatrixAuthGateway>(services, ServiceLifetime.Scoped);
        AssertRegistered<IMemoryCache>(services, ServiceLifetime.Singleton);
    }

    [Fact]
    public void AddMatrixGateways_ResolvesInABareServiceProvider()
    {
        var policy = new AllowAllPolicy();
        var services = new ServiceCollection().AddLogging().AddMatrixGateways(policy);
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();

        Assert.Same(policy, provider.GetRequiredService<IHomeserverDestinationPolicy>());
        Assert.IsType<HomeserverDiscoveryClient>(provider.GetRequiredService<IHomeserverDiscoveryClient>());
        Assert.Same(
            scope1.ServiceProvider.GetRequiredService<IHomeserverDiscoveryClient>(),
            scope2.ServiceProvider.GetRequiredService<IHomeserverDiscoveryClient>());

        var gateway1 = scope1.ServiceProvider.GetRequiredService<IMatrixAuthGateway>();
        Assert.IsType<MatrixAuthGateway>(gateway1);
        Assert.Same(gateway1, scope1.ServiceProvider.GetRequiredService<IMatrixAuthGateway>());
        Assert.NotSame(gateway1, scope2.ServiceProvider.GetRequiredService<IMatrixAuthGateway>());
    }

    [Fact]
    public void AddMatrixGateways_KeepsTheAppsOwnMemoryCache()
    {
        var services = new ServiceCollection().AddMemoryCache().AddMatrixGateways(new AllowAllPolicy());

        Assert.Single(services, d => d.ServiceType == typeof(IMemoryCache));
    }

    [Fact]
    public void AddMatrixGateways_WithoutAPolicy_Throws()
    {
        var services = new ServiceCollection();

        var ex = Assert.Throws<ArgumentNullException>(() => services.AddMatrixGateways(null!));

        Assert.Equal("policy", ex.ParamName);
        Assert.Empty(services);
    }

    private static void AssertRegistered<TService>(IServiceCollection services, ServiceLifetime lifetime)
    {
        var descriptor = Assert.Single(services, d => d.ServiceType == typeof(TService));
        Assert.Equal(lifetime, descriptor.Lifetime);
    }

    private static void AssertRegistered<TService, TImplementation>(IServiceCollection services, ServiceLifetime lifetime)
    {
        var descriptor = Assert.Single(services, d => d.ServiceType == typeof(TService));
        Assert.Equal(lifetime, descriptor.Lifetime);
        Assert.Equal(typeof(TImplementation), descriptor.ImplementationType);
    }

    private sealed class AllowAllPolicy : IHomeserverDestinationPolicy
    {
        public void EnsureEntryAllowed(Uri uri)
        {
        }

        public void EnsureHopAllowed(Uri uri)
        {
        }

        public bool IsAddressAllowed(string host, int port, IPAddress address) => true;
    }
}
