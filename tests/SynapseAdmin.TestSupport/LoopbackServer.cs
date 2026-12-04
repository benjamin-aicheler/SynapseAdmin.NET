using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace SynapseAdmin.Tests.TestSupport;

/// <summary>One request the <see cref="LoopbackServer"/> received: method, path without query, and body.</summary>
internal sealed record RecordedRequest(string Method, string Path, string Body);

/// <summary>Minimal HTTP/1.1 server on 127.0.0.1 that records every request it receives.</summary>
internal sealed class LoopbackServer : IDisposable
{
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _cts = new();
    private readonly Func<RecordedRequest, (int Status, string Body, string? Location)> _handler;
    private readonly ConcurrentQueue<RecordedRequest> _requests = new();

    public LoopbackServer(Func<RecordedRequest, (int Status, string Body, string? Location)> handler)
    {
        _handler = handler;
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        _ = AcceptLoopAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
    public string BaseUrl => $"http://127.0.0.1:{Port}";
    public IReadOnlyCollection<RecordedRequest> Requests => _requests.ToArray();

    private async Task AcceptLoopAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await _listener.AcceptTcpClientAsync(_cts.Token);
            }
            catch
            {
                return;
            }

            _ = HandleAsync(client);
        }
    }

    private async Task HandleAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                var stream = client.GetStream();
                var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
                var requestLine = await reader.ReadLineAsync(_cts.Token);
                if (string.IsNullOrEmpty(requestLine))
                {
                    return;
                }

                var parts = requestLine.Split(' ');
                var contentLength = 0;
                string? line;
                while (!string.IsNullOrEmpty(line = await reader.ReadLineAsync(_cts.Token)))
                {
                    if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                    {
                        contentLength = int.Parse(line["Content-Length:".Length..].Trim());
                    }
                }

                var buffer = new char[contentLength];
                var read = 0;
                while (read < contentLength)
                {
                    var n = await reader.ReadAsync(buffer.AsMemory(read), _cts.Token);
                    if (n == 0) break;
                    read += n;
                }

                var request = new RecordedRequest(parts[0], parts[1].Split('?')[0], new string(buffer, 0, read));
                _requests.Enqueue(request);

                var (status, body, location) = _handler(request);
                var bodyBytes = Encoding.UTF8.GetBytes(body);
                var header = new StringBuilder()
                    .Append($"HTTP/1.1 {status} X\r\n")
                    .Append("Content-Type: application/json\r\n")
                    .Append($"Content-Length: {bodyBytes.Length}\r\n")
                    .Append("Connection: close\r\n");
                if (location is not null)
                {
                    header.Append($"Location: {location}\r\n");
                }

                header.Append("\r\n");
                await stream.WriteAsync(Encoding.ASCII.GetBytes(header.ToString()), _cts.Token);
                await stream.WriteAsync(bodyBytes, _cts.Token);
                await stream.FlushAsync(_cts.Token);
            }
            catch
            {
                // Test server: ignore broken connections.
            }
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _listener.Stop();
    }
}
