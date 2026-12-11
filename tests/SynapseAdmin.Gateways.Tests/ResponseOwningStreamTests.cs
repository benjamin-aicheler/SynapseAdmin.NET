using SynapseAdmin.Gateways.Infrastructure;
using Xunit;

namespace SynapseAdmin.Gateways.Tests;

/// <summary>
/// <see cref="ResponseOwningStream"/> (#696): a read-only, forward-only view of a media response body that owns the
/// response. Reads pass through to the body; disposing, synchronously or asynchronously and however often, disposes the
/// body and the response once.
/// </summary>
public sealed class ResponseOwningStreamTests
{
    private static readonly byte[] Body = "0123456789"u8.ToArray();

    private readonly CountingStream _inner = new(Body);
    private readonly CountingResponse _response = new();

    private ResponseOwningStream Create() => new(_response, _inner);

    // ---- Pass-through reads ----------------------------------------------------------------------------------------

    [Fact]
    public void Read_ArrayAndSpan_PassThrough()
    {
        using var stream = Create();
        var buffer = new byte[4];

        Assert.Equal(4, stream.Read(buffer, 0, 4));
        Assert.Equal("0123"u8.ToArray(), buffer);
        Assert.Equal(4, stream.Read(buffer.AsSpan()));
        Assert.Equal("4567"u8.ToArray(), buffer);
    }

    [Fact]
    public async Task ReadAsync_ArrayAndMemory_PassThrough()
    {
        await using var stream = Create();
        var buffer = new byte[4];

        Assert.Equal(4, await stream.ReadAsync(buffer, 0, 4, CancellationToken.None));
        Assert.Equal("0123"u8.ToArray(), buffer);
        Assert.Equal(4, await stream.ReadAsync(buffer.AsMemory()));
        Assert.Equal("4567"u8.ToArray(), buffer);
    }

    /// <summary>The body's token reaches the inner stream: a cancelled relay stops reading.</summary>
    [Fact]
    public async Task ReadAsync_PassesTheCancellationToken()
    {
        await using var stream = Create();
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => stream.ReadAsync(new byte[4], 0, 4, cts.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => stream.ReadAsync(new byte[4].AsMemory(), cts.Token).AsTask());
    }

    [Fact]
    public async Task CopyToAsync_CopiesTheWholeBody()
    {
        await using var stream = Create();
        using var destination = new MemoryStream();

        await stream.CopyToAsync(destination);

        Assert.Equal(Body, destination.ToArray());
    }

    // ---- Read-only, forward-only -----------------------------------------------------------------------------------

    [Fact]
    public void Capabilities_ReadOnly_NotSeekable()
    {
        using var stream = Create();

        Assert.True(stream.CanRead);
        Assert.False(stream.CanSeek);
        Assert.False(stream.CanWrite);
    }

    /// <summary>Length, position, seeking and writing are not supported, even though the inner stream supports them.</summary>
    [Fact]
    public void SeekingAndWriting_AreNotSupported()
    {
        using var stream = Create();

        Assert.Throws<NotSupportedException>(() => stream.Length);
        Assert.Throws<NotSupportedException>(() => stream.Position);
        Assert.Throws<NotSupportedException>(() => stream.Position = 1);
        Assert.Throws<NotSupportedException>(() => stream.Seek(1, SeekOrigin.Begin));
        Assert.Throws<NotSupportedException>(() => stream.SetLength(1));
        Assert.Throws<NotSupportedException>(() => stream.Write(new byte[1], 0, 1));
        stream.Flush();
        Assert.Equal(0, _inner.Position);
    }

    /// <summary>A closed inner stream reads as not readable.</summary>
    [Fact]
    public void CanRead_FollowsTheInnerStream()
    {
        using var stream = Create();
        _inner.Dispose();

        Assert.False(stream.CanRead);
    }

    // ---- Disposal --------------------------------------------------------------------------------------------------

    [Fact]
    public void Dispose_DisposesBodyAndResponseOnce()
    {
        var stream = Create();

        stream.Dispose();
        stream.Dispose();

        Assert.Equal((1, 1), (_inner.Disposals, _response.Disposals));
    }

    [Fact]
    public async Task DisposeAsync_DisposesBodyAndResponseOnce()
    {
        var stream = Create();

        await stream.DisposeAsync();
        await stream.DisposeAsync();

        Assert.Equal((1, 1), (_inner.Disposals, _response.Disposals));
    }

    /// <summary>Mixing both, in either order, still disposes each once.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SyncAndAsyncDispose_DisposeBodyAndResponseOnce(bool syncFirst)
    {
        var stream = Create();

        if (syncFirst)
        {
            stream.Dispose();
            await stream.DisposeAsync();
        }
        else
        {
            await stream.DisposeAsync();
            stream.Dispose();
        }

        Assert.Equal((1, 1), (_inner.Disposals, _response.Disposals));
    }

    // ---- OpenAsync -------------------------------------------------------------------------------------------------

    /// <summary><see cref="ResponseOwningStream.OpenAsync"/> wraps the response's body, and disposing the stream disposes the response.</summary>
    [Fact]
    public async Task OpenAsync_WrapsTheResponseBody()
    {
        var response = new CountingResponse { Content = new StreamContent(new MemoryStream(Body)) };

        var stream = await ResponseOwningStream.OpenAsync(response, CancellationToken.None);
        using var destination = new MemoryStream();
        await stream.CopyToAsync(destination);
        await stream.DisposeAsync();

        Assert.IsType<ResponseOwningStream>(stream);
        Assert.Equal(Body, destination.ToArray());
        Assert.Equal(1, response.Disposals);
    }

    private sealed class CountingStream(byte[] buffer) : MemoryStream(buffer)
    {
        public int Disposals { get; private set; }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Disposals++;
            base.Dispose(disposing);
        }

        // MemoryStream's DisposeAsync calls Dispose(), so both paths count here.
    }

    private sealed class CountingResponse : HttpResponseMessage
    {
        public int Disposals { get; private set; }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Disposals++;
            base.Dispose(disposing);
        }
    }
}
