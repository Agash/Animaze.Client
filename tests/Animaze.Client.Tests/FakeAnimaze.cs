using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Channels;

namespace Animaze.Client.Tests;

/// <summary>Animaze's API on this machine: answers each action with what a test sets, or else confirms it.</summary>
internal sealed class FakeAnimaze : IAsyncDisposable
{
    private readonly HttpListener _listener = new();
    private readonly ConcurrentDictionary<string, string?> _answers = new(StringComparer.Ordinal);
    private readonly Channel<JsonElement> _requests = Channel.CreateUnbounded<JsonElement>();
    private readonly Channel<WebSocket> _sockets = Channel.CreateUnbounded<WebSocket>();
    private readonly CancellationTokenSource _stop = new();
    private readonly TaskCompletionSource _closed = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );
    private readonly Task _serving;

    public FakeAnimaze()
    {
        using TcpListener probe = new(IPAddress.Loopback, 0);
        probe.Start();
        string port = ((IPEndPoint)probe.LocalEndpoint).Port.ToString(CultureInfo.InvariantCulture);
        probe.Stop();
        _listener.Prefixes.Add($"http://localhost:{port}/");
        _listener.Start();
        Endpoint = new($"ws://localhost:{port}/");
        _serving = ServeAsync();
    }

    public Uri Endpoint { get; }

    /// <summary>Gets a task that ends when a client has sent its close frame.</summary>
    public Task ClosedByClient => _closed.Task;

    public static Task SendAsync(WebSocket socket, string json, CancellationToken ct) =>
        socket.SendAsync(
            Encoding.UTF8.GetBytes(json),
            WebSocketMessageType.Text,
            endOfMessage: true,
            ct
        );

    /// <summary>Sets the answer to an action, without its action and id; null leaves it unanswered.</summary>
    public FakeAnimaze Answers(string action, string? json)
    {
        _answers[action] = json;
        return this;
    }

    public async Task<AnimazeClient> ConnectAsync(CancellationToken ct)
    {
        AnimazeClient client = new(new() { Endpoint = Endpoint });
        await client.ConnectAsync(ct);
        return client;
    }

    /// <summary>The next request, without its id.</summary>
    public async Task<string> RequestAsync(CancellationToken ct)
    {
        JsonObject request = JsonObject.Create(await _requests.Reader.ReadAsync(ct)) ?? [];
        Assert.IsTrue(request.Remove("id"));
        return request.ToJsonString();
    }

    public async Task<WebSocket> SocketAsync(CancellationToken ct) =>
        await _sockets.Reader.ReadAsync(ct);

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Close();
        await _serving;
        _stop.Dispose();
    }

    private async Task ServeAsync()
    {
        try
        {
            while (true)
            {
                HttpListenerContext context = await _listener.GetContextAsync();
                WebSocket socket = (
                    await context.AcceptWebSocketAsync(subProtocol: null)
                ).WebSocket;
                await _sockets.Writer.WriteAsync(socket, _stop.Token);
                await AnswerAsync(socket);
            }
        }
        catch (Exception ex)
            when (ex
                    is OperationCanceledException
                        or HttpListenerException
                        or ObjectDisposedException
                        or WebSocketException
            )
        {
            // The test is over.
        }
    }

    private async Task AnswerAsync(WebSocket socket)
    {
        byte[] buffer = new byte[4096];
        while (
            await socket.ReceiveAsync(buffer.AsMemory(), _stop.Token)
                is { MessageType: WebSocketMessageType.Text } received
        )
        {
            var request = JsonElement.Parse(buffer.AsSpan(0, received.Count));
            await _requests.Writer.WriteAsync(request, _stop.Token);
            string action = request.GetProperty("action").GetString() ?? string.Empty;
            if (_answers.GetValueOrDefault(action, "{}") is { } json)
            {
                JsonObject answer = JsonNode.Parse(json)?.AsObject() ?? [];
                answer["action"] = action;
                answer["id"] = request.GetProperty("id").GetString();
                await SendAsync(socket, answer.ToJsonString(), _stop.Token);
            }
        }

        _ = _closed.TrySetResult();
    }
}
