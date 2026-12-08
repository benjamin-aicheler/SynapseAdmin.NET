using System.Reflection;
using System.Runtime.CompilerServices;
using SynapseAdmin.Gateways.Infrastructure;
using SynapseAdmin.Gateways.Interfaces;
using Xunit;

namespace SynapseAdmin.Gateways.Tests;

/// <summary>
/// What the gateway assembly may and may not contain (ARCHITECTURE.md ADR 0007). The app's side of the boundary is in
/// <c>AppBoundaryTests</c> (SynapseAdmin.Tests).
/// </summary>
public class GatewayAssemblyBoundaryTests
{
    private static readonly Assembly Gateway = typeof(MatrixAuthGateway).Assembly;

    private static readonly string[] SdkAssemblies = ["LibMatrix", "LibMatrix.EventTypes", "ArcaneLibs"];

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

    /// <summary>The concrete gateways are reached through the gateway interfaces only, so none of them is public.</summary>
    [Theory]
    [InlineData("SynapseAdmin.Gateways.Infrastructure.SynapseAdminGateway")]
    [InlineData("SynapseAdmin.Gateways.Infrastructure.MatrixGatewayBase")]
    [InlineData("SynapseAdmin.Gateways.Infrastructure.TuwunelAdminGateway")]
    [InlineData("SynapseAdmin.Gateways.Infrastructure.GenericMatrixGateway")]
    [InlineData("SynapseAdmin.Gateways.Infrastructure.ResponseOwningStream")]
    [InlineData("SynapseAdmin.Gateways.Infrastructure.Serialization.JsonStringConverter")]
    public void ConcreteType_IsNotPublic(string typeName)
    {
        var type = Gateway.GetType(typeName, throwOnError: true)!;

        Assert.False(type.IsVisible, $"{typeName} is public.");
    }

    /// <summary>The policy hook has only the three checks the gateway calls.</summary>
    [Fact]
    public void DestinationPolicy_HasOnlyTheChecksTheGatewayCalls()
    {
        var members = typeof(IHomeserverDestinationPolicy).GetMembers().Select(m => m.Name).Order(StringComparer.Ordinal);

        Assert.Equal(["EnsureEntryAllowed", "EnsureHopAllowed", "IsAddressAllowed"], members);
    }

    /// <summary>Only the gateway's own tests see its internals; the app and the app tests use its public API.</summary>
    [Fact]
    public void Internals_AreVisibleToTheGatewayTestsOnly()
    {
        var friends = Gateway.GetCustomAttributes<InternalsVisibleToAttribute>().Select(a => a.AssemblyName);

        Assert.Equal(["SynapseAdmin.Gateways.Tests"], friends);
    }

    /// <summary>
    /// Only the gateway knows LibMatrix and ArcaneLibs: no public type exposes one of their types, not as a base type
    /// or interface, and not in a public or protected constructor, method, property, field or event, generic
    /// arguments included.
    /// </summary>
    [Fact]
    public void PublicApi_ExposesNoLibMatrixOrArcaneLibsType()
    {
        var leaks = Gateway.GetExportedTypes()
            .SelectMany(type => ExposedTypes(type).Select(exposed => (Member: Describe(type, exposed.Member), exposed.Type)))
            .SelectMany(e => Expand(e.Type).Select(t => (e.Member, Type: t)))
            .Where(e => SdkAssemblies.Contains(e.Type.Assembly.GetName().Name))
            .Select(e => $"{e.Member}: {e.Type.FullName}")
            .Distinct()
            .ToList();

        Assert.True(leaks.Count == 0, "Public API exposes SDK types:\n" + string.Join("\n", leaks));
    }

    private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static string Describe(Type type, string? member) => member is null ? type.FullName! : $"{type.FullName}.{member}";

    /// <summary>The types a public type shows to other assemblies, with the member that shows each (null: the type itself).</summary>
    private static IEnumerable<(string? Member, Type Type)> ExposedTypes(Type type)
    {
        if (type.BaseType is { } baseType) yield return (null, baseType);
        foreach (var contract in type.GetInterfaces()) yield return (null, contract);

        foreach (var constructor in type.GetConstructors(Declared).Where(IsVisibleOutside))
            foreach (var parameter in constructor.GetParameters())
                yield return (".ctor", parameter.ParameterType);

        foreach (var method in type.GetMethods(Declared).Where(m => IsVisibleOutside(m) && !m.IsSpecialName))
        {
            yield return (method.Name, method.ReturnType);
            foreach (var parameter in method.GetParameters()) yield return (method.Name, parameter.ParameterType);
        }

        foreach (var property in type.GetProperties(Declared).Where(p => p.GetAccessors(nonPublic: true).Any(IsVisibleOutside)))
            yield return (property.Name, property.PropertyType);

        foreach (var field in type.GetFields(Declared).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly))
            yield return (field.Name, field.FieldType);

        foreach (var @event in type.GetEvents(Declared).Where(e => e.AddMethod is { } add && IsVisibleOutside(add)))
            yield return (@event.Name, @event.EventHandlerType!);
    }

    private static bool IsVisibleOutside(MethodBase method) => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly;

    /// <summary>The type itself, and every type it is built from: element types and generic arguments.</summary>
    private static IEnumerable<Type> Expand(Type type)
    {
        yield return type;
        if (type.HasElementType)
            foreach (var inner in Expand(type.GetElementType()!)) yield return inner;
        if (type.IsGenericType)
            foreach (var argument in type.GetGenericArguments())
                foreach (var inner in Expand(argument)) yield return inner;
    }
}
