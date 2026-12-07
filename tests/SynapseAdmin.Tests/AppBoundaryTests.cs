using Xunit;

namespace SynapseAdmin.Tests;

/// <summary>
/// The app's side of the gateway boundary (ARCHITECTURE.md ADR 0006 and 0007). The gateway's side is in
/// <c>GatewayAssemblyBoundaryTests</c> (SynapseAdmin.Gateways.Tests).
/// </summary>
public class AppBoundaryTests
{
    private static readonly string[] GatewayNamespaces =
    [
        "SynapseAdmin.Gateways.Infrastructure",
        "SynapseAdmin.Gateways.Interfaces",
        "SynapseAdmin.Gateways.Models.Requests",
        "SynapseAdmin.Gateways.Models.Responses",
    ];

    private static readonly string[] SdkAssemblies = ["LibMatrix", "LibMatrix.EventTypes", "ArcaneLibs"];

    /// <summary>Gateway code lives in the gateway project: the app defines no type in the gateway's namespaces.</summary>
    [Fact]
    public void App_DefinesNoTypeInTheGatewayNamespaces()
    {
        var misplaced = typeof(Program).Assembly.GetTypes()
            .Where(t => t.Namespace is { } ns && GatewayNamespaces.Contains(ns))
            .Select(t => t.FullName)
            .ToList();

        Assert.Empty(misplaced);
    }

    /// <summary>
    /// Only the gateway knows the Matrix SDK (ADR 0001 and 0007): neither the app nor its tests reference
    /// <c>LibMatrix</c>, <c>LibMatrix.EventTypes</c> or <c>ArcaneLibs</c>. The compiler only records a reference to an
    /// assembly whose types the code uses, so a single use of an SDK type makes this fail.
    /// </summary>
    [Fact]
    public void App_AndItsTests_ReferenceNoMatrixSdkAssembly()
    {
        var references = new[] { typeof(Program).Assembly, typeof(AppBoundaryTests).Assembly }
            .SelectMany(assembly => assembly.GetReferencedAssemblies().Select(reference => $"{assembly.GetName().Name} -> {reference.Name}"))
            .Where(reference => SdkAssemblies.Any(sdk => reference.EndsWith($" -> {sdk}", StringComparison.Ordinal)))
            .ToList();

        Assert.Empty(references);
    }

    /// <summary>
    /// The app follows the Synapse Admin API for every homeserver and never varies by server (ADR 0006): outside the
    /// gateway, only the dashboard names <c>ServerBrand</c>, to display it.
    /// </summary>
    [Fact]
    public void Only_TheDashboard_NamesServerBrand()
    {
        var app = Path.Combine(FindRepositoryRoot(), "src", "SynapseAdmin");

        var files = Directory.EnumerateFiles(app, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs", StringComparison.Ordinal) || f.EndsWith(".razor", StringComparison.Ordinal))
            .Where(f => !IsBuildOutput(Path.GetRelativePath(app, f)))
            .Where(f => File.ReadAllText(f).Contains("ServerBrand", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(app, f).Replace('\\', '/'))
            .ToList();

        Assert.Equal(["Components/Pages/Home.razor"], files);
    }

    private static bool IsBuildOutput(string relativePath)
    {
        var first = relativePath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
        return first is "bin" or "obj";
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "SynapseAdmin.NET.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException($"No SynapseAdmin.NET.slnx above {AppContext.BaseDirectory}: the source scan needs the repository.");
    }
}
