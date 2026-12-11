using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.JSInterop;

namespace SynapseAdmin.Tests.TestSupport;

/// <summary>
/// In-memory stand-in for the browser's <c>localStorage</c>, as <see cref="ProtectedLocalStorage"/> calls it. Set
/// <see cref="ReadError"/>, <see cref="WriteError"/> or <see cref="RemoveError"/> to make reads, writes or removals fail,
/// as they do while prerendering or after the circuit has lost its browser.
/// </summary>
internal sealed class FakeLocalStorageJsRuntime : IJSRuntime
{
    private readonly Dictionary<string, string> _items = [];

    /// <summary>Thrown by every <c>localStorage.getItem</c> call when set.</summary>
    public Exception? ReadError { get; set; }

    /// <summary>Thrown by every <c>localStorage.setItem</c> call when set.</summary>
    public Exception? WriteError { get; set; }

    /// <summary>Thrown by every <c>localStorage.removeItem</c> call when set.</summary>
    public Exception? RemoveError { get; set; }

    /// <summary>The keys currently stored.</summary>
    public IReadOnlyCollection<string> Keys => _items.Keys;

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
        InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        var key = (string)args![0]!;
        switch (identifier)
        {
            case "localStorage.getItem":
                if (ReadError != null) throw ReadError;
                return new ValueTask<TValue>((TValue)(object)_items.GetValueOrDefault(key)!);
            case "localStorage.setItem":
                if (WriteError != null) throw WriteError;
                _items[key] = (string)args[1]!;
                break;
            case "localStorage.removeItem":
                if (RemoveError != null) throw RemoveError;
                _items.Remove(key);
                break;
            default:
                throw new NotSupportedException($"Unexpected JS call: {identifier}");
        }
        return default;
    }
}
