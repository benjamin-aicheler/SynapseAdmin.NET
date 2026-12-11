using System.Runtime.CompilerServices;
using SynapseAdmin.TestSupport;

namespace SynapseAdmin.Gateways.Tests.TestSupport;

/// <summary>
/// Settings for the whole test process, applied when the test assembly loads, before any test runs.
/// </summary>
internal static class TestProcessSetup
{
    /// <summary>Connects to the loopback fake homeservers directly, even when the environment sets a proxy.</summary>
    [ModuleInitializer]
    internal static void Apply() => DirectConnections.Apply();
}
