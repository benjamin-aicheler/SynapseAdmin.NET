using System.Reflection;
using System.Runtime.CompilerServices;
using SynapseAdmin.Infrastructure.Gateways;
using SynapseAdmin.Interfaces;
using Xunit;

namespace SynapseAdmin.Tests;

/// <summary>
/// What the gateway assembly may and may not contain (ARCHITECTURE.md ADR 0007). The app's side of the boundary is in
/// <c>AppBoundaryTests</c> (SynapseAdmin.Tests).
/// </summary>
public class GatewayAssemblyBoundaryTests
{
    private static readonly Assembly Gateway = typeof(MatrixAuthGateway).Assembly;

    /// <summary>
    /// The gateway needs no ASP.NET Core host and knows nothing of the app: it references neither the app assembly, nor
    /// MudBlazor, nor any ASP.NET Core assembly.
    /// </summary>
    [Fact]
    public void References_NeitherTheApp_NorMudBlazor_NorAspNetCore()
    {
        var forbidden = Gateway.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => name == "SynapseAdmin" || name == "MudBlazor" || name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal))
            .ToList();

        Assert.Empty(forbidden);
    }

    /// <summary>The gateway doesn't decide where it may connect: the app implements the destination policy.</summary>
    [Fact]
    public void ImplementsNoDestinationPolicy()
    {
        var implementations = Gateway.GetTypes()
            .Where(t => !t.IsInterface && typeof(IHomeserverDestinationPolicy).IsAssignableFrom(t))
            .Select(t => t.FullName)
            .ToList();

        Assert.Empty(implementations);
    }

    /// <summary>Only the gateway's own tests see its internals; the app and the app tests use its public API.</summary>
    [Fact]
    public void Internals_AreVisibleToTheGatewayTestsOnly()
    {
        var friends = Gateway.GetCustomAttributes<InternalsVisibleToAttribute>().Select(a => a.AssemblyName);

        Assert.Equal(["SynapseAdmin.Gateways.Tests"], friends);
    }
}
