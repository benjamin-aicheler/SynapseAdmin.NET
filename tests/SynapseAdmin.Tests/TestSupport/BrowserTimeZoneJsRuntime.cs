using Microsoft.JSInterop;

namespace SynapseAdmin.Tests.TestSupport;

/// <summary>
/// A JS runtime whose <c>timezone-interop.js</c> module reports <paramref name="timeZoneId"/> as the browser's time zone,
/// for a real <see cref="SynapseAdmin.Services.TimeZoneService"/> in tests. bUnit's own JS interop can't return a module
/// from <c>import</c>.
/// </summary>
internal sealed class BrowserTimeZoneJsRuntime(string timeZoneId) : IJSRuntime
{
    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
        identifier == "import"
            ? new ValueTask<TValue>((TValue)(IJSObjectReference)new Module(timeZoneId))
            : throw new NotSupportedException($"Unexpected JS call: {identifier}");

    private sealed class Module(string timeZoneId) : IJSObjectReference
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            InvokeAsync<TValue>(identifier, CancellationToken.None, args);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            identifier == "getBrowserTimeZone"
                ? new ValueTask<TValue>((TValue)(object)timeZoneId)
                : throw new NotSupportedException($"Unexpected module call: {identifier}");

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
