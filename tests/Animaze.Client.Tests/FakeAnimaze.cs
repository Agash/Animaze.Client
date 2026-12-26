using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Animaze.Client.Tests;

/// <summary>Animaze's API on this machine: answers each action with what a test sets, or else confirms it.</summary>
internal sealed class FakeAnimaze : IAsyncDisposable
{
    private readonly WebApplication _app;
    private readonly ConcurrentDictionary<string, string?> _answers = new(StringComparer.Ordinal)
    {
        ["GetItemIcon"] = """{"image":""}""",
    };
    private readonly Channel<JsonElement> _requests = Channel.CreateUnbounded<JsonElement>();
    private readonly Channel<WebSocket> _sockets = Channel.CreateUnbounded<WebSocket>();
    private readonly CancellationTokenSource _stop = new();
    private readonly TaskCompletionSource _closed = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );

    private FakeAnimaze()
    {
        WebApplicationBuilder builder = WebApplication.CreateEmptyBuilder(new());
        _ = builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");
        _app = builder.Build();
        _ = _app.UseWebSockets();
        _app.Run(ServeAsync);
    }

    public Uri Endpoint =>
        new(_app.Urls.Single().Replace("http:", "ws:", StringComparison.Ordinal));

    /// <summary>Gets a task that ends when a client has sent its close frame.</summary>
    public Task ClosedByClient => _closed.Task;

    public static async Task<FakeAnimaze> StartAsync(CancellationToken ct)
    {
        FakeAnimaze app = new();
        await app._app.StartAsync(ct);
        return app;
    }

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
        await _app.DisposeAsync();
        _stop.Dispose();
    }

    private async Task ServeAsync(HttpContext context)
    {
        using WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();
        await _sockets.Writer.WriteAsync(socket, _stop.Token);
        try
        {
            await AnswerAsync(socket);
        }
        catch (Exception ex) when (ex is OperationCanceledException or WebSocketException)
        {
            // The test ended the connection or is over.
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
