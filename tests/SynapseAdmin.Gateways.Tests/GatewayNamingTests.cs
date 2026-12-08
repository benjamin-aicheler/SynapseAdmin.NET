using System.Reflection;
using System.Runtime.CompilerServices;
using SynapseAdmin.Gateways.Infrastructure;
using Xunit;

namespace SynapseAdmin.Gateways.Tests;

/// <summary>
/// The gateway's own namespaces and type names (#643): every gateway type lives under <c>SynapseAdmin.Gateways</c>,
/// the wire DTOs carry no prefix and no <c>Result</c> suffix, and no public gateway type has the name of a public Matrix SDK type
/// (ARCHITECTURE.md ADR 0008).
/// </summary>
public class GatewayNamingTests
{
    private static readonly Assembly Gateway = typeof(MatrixAuthGateway).Assembly;

    private static readonly string[] SdkAssemblies = ["LibMatrix", "LibMatrix.EventTypes", "ArcaneLibs"];

    /// <summary>No gateway type is in a namespace of the app's: every one is under <c>SynapseAdmin.Gateways</c>.</summary>
    [Fact]
    public void EveryType_LivesUnderSynapseAdminGateways()
    {
        var outside = Gateway.GetTypes()
            .Where(t => !t.IsNested && !t.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))
            .Select(t => t.Namespace)
            .OfType<string>()
            .Where(ns => (ns == "SynapseAdmin" || ns.StartsWith("SynapseAdmin.", StringComparison.Ordinal))
                && ns != "SynapseAdmin.Gateways" && !ns.StartsWith("SynapseAdmin.Gateways.", StringComparison.Ordinal))
            .Distinct();

        Assert.Empty(outside);
    }

    /// <summary>
    /// The DTOs carry no prefix: the namespace says whose they are. No public top-level type in the gateway's
    /// <c>Models.Requests</c> and <c>Models.Responses</c> namespaces starts with <c>Gateway</c> or <c>Synapse</c>, and no
    /// nested one repeats the name of the type it is nested in.
    /// </summary>
    [Fact]
    public void EveryDto_IsNamedWithoutAPrefix()
    {
        var misnamed = Gateway.GetExportedTypes()
            .Where(t => t.Namespace is { } ns
                && (ns.EndsWith(".Models.Requests", StringComparison.Ordinal) || ns.EndsWith(".Models.Responses", StringComparison.Ordinal)))
            .Where(t => t.DeclaringType is { } outer
                ? t.Name.StartsWith(outer.Name, StringComparison.Ordinal)
                : t.Name.StartsWith("Gateway", StringComparison.Ordinal) || t.Name.StartsWith("Synapse", StringComparison.Ordinal))
            .Select(t => t.FullName);

        Assert.Empty(misnamed);
    }

    /// <summary>
    /// A response body is named <c>…Response</c>, never <c>…Result</c>: in the app, a result is an operation's outcome
    /// (<c>OperationResult</c>), and the <c>…Result</c> names came from <c>LibMatrix</c>. No type in the gateway's
    /// <c>Models.Requests</c> and <c>Models.Responses</c> namespaces ends with <c>Result</c>.
    /// </summary>
    [Fact]
    public void NoDto_IsNamedResult()
    {
        var misnamed = Gateway.GetExportedTypes()
            .Where(t => t.Namespace is { } ns
                && (ns.EndsWith(".Models.Requests", StringComparison.Ordinal) || ns.EndsWith(".Models.Responses", StringComparison.Ordinal)))
            .Where(t => t.Name.EndsWith("Result", StringComparison.Ordinal))
            .Select(t => t.FullName);

        Assert.Empty(misnamed);
    }

    /// <summary>
    /// No public top-level gateway type has the simple name of a public top-level type in <c>LibMatrix</c>,
    /// <c>LibMatrix.EventTypes</c> or <c>ArcaneLibs</c>, so importing an SDK namespace in the gateway can't make a name
    /// ambiguous or bind the SDK's type instead of the gateway's.
    /// </summary>
    [Fact]
    public void NoPublicType_SharesANameWithTheSdk()
    {
        var sdkNames = SdkAssemblies
            .Select(Assembly.Load)
            .SelectMany(assembly => assembly.GetExportedTypes())
            .Where(t => !t.IsNested)
            .Select(t => t.Name)
            .ToHashSet(StringComparer.Ordinal);

        var clashes = Gateway.GetExportedTypes()
            .Where(t => !t.IsNested && sdkNames.Contains(t.Name))
            .Select(t => t.Name);

        Assert.Empty(clashes);
    }
}
