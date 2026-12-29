using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;

namespace Animaze.Client.Internal;

/// <summary>One connection to Animaze, from its opening to its end: sends requests, and matches the answers by id.</summary>
internal sealed partial class AnimazeConnection : IAsyncDisposable
{
    private const int ReadSize = 4096;

    private static readonly TimeSpan _closeTimeout = TimeSpan.FromSeconds(2);

    private readonly ClientWebSocket _socket;
    private readonly AnimazeClientOptions _options;
    private readonly ILogger _logger;
    private readonly Action<MessageHeader, ReadOnlyMemory<byte>> _onEvent;
    private readonly ConcurrentDictionary<string, TaskCompletionSource<byte[]>> _waiting = new(
        StringComparer.Ordinal
    );

    [SuppressMessage(
        "Usage",
        "CA2213",
        Justification = "Holds nothing to free while its wait handle is unused, and a send may still release it."
    )]
    private readonly SemaphoreSlim _sending = new(1, 1);
    private readonly CancellationTokenSource _stop = new();
    private long _lastId;
    private volatile bool _hasEnded;

    private AnimazeConnection(
        ClientWebSocket socket,
        AnimazeClientOptions options,
        ILogger logger,
        Action<MessageHeader, ReadOnlyMemory<byte>> onEvent
    )
    {
        _socket = socket;
        _options = options;
        _logger = logger;
        _onEvent = onEvent;
        Completion = Task.Run(ReceiveAsync, CancellationToken.None);
    }

    /// <summary>Gets a task that ends when the connection does, whichever side ended it. It never fails.</summary>
    public Task Completion { get; }

    public static async Task<AnimazeConnection> OpenAsync(
        AnimazeClientOptions options,
        ILogger logger,
        Action<MessageHeader, ReadOnlyMemory<byte>> onEvent,
        CancellationToken ct
    )
    {
        ClientWebSocket socket = new();
        try
        {
            await socket.ConnectAsync(options.Endpoint, ct).ConfigureAwait(false);
            return new(socket, options, logger, onEvent);
        }
        catch (WebSocketException ex)
        {
            socket.Dispose();
            throw new AnimazeException(
                $"Could not connect to Animaze at {options.Endpoint.AbsoluteUri}. Is its API enabled?",
                ex
            );
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    public async Task<TAnswer> SendAsync<TArguments, TAnswer>(
        string action,
        TArguments arguments,
        JsonTypeInfo<TArguments> argumentsType,
        JsonTypeInfo<TAnswer> answerType,
        CancellationToken ct
    )
    {
        string id = Interlocked.Increment(ref _lastId).ToString(CultureInfo.InvariantCulture);
        TaskCompletionSource<byte[]> waiting = new(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        _waiting[id] = waiting;
        try
        {
            if (_hasEnded)
            {
                throw Closed(cause: null);
            }

            await WriteAsync(Request(action, id, arguments, argumentsType), ct)
                .ConfigureAwait(false);
            byte[] answer = await waiting
                .Task.WaitAsync(_options.RequestTimeout, _options.TimeProvider, ct)
                .ConfigureAwait(false);
            return Read(action, answer, answerType);
        }
        catch (TimeoutException ex)
        {
            throw new AnimazeException(
                $"Animaze did not answer '{action}' within {_options.RequestTimeout.TotalSeconds.ToString(CultureInfo.InvariantCulture)} seconds.",
                ex
            );
        }
        finally
        {
            _ = _waiting.TryRemove(id, out _);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await CloseOutputAsync().ConfigureAwait(false);
        await _stop.CancelAsync().ConfigureAwait(false);
        await Completion.ConfigureAwait(false);
        _socket.Dispose();
        _stop.Dispose();
    }

    // The arguments stand beside the action and the id, in one object.
    private static byte[] Request<TArguments>(
        string action,
        string id,
        TArguments arguments,
        JsonTypeInfo<TArguments> argumentsType
    )
    {
        JsonObject request = JsonSerializer.SerializeToNode(arguments, argumentsType)?.AsObject()
            ?? [];
        _ = request.Remove("action");
        _ = request.Remove("id");
        request.Insert(0, "action", action);
        request.Insert(1, "id", id);
        return Encoding.UTF8.GetBytes(request.ToJsonString());
    }

    private static TAnswer Read<TAnswer>(
        string action,
        byte[] answer,
        JsonTypeInfo<TAnswer> answerType
    )
    {
        try
        {
            return
                JsonSerializer.Deserialize(answer, AnimazeJsonContext.Default.MessageHeader)
                    is { Error: { } error }
                ? throw new AnimazeException($"Animaze refused '{action}': {error}")
                {
                    Action = action,
                }
                : JsonSerializer.Deserialize(answer, answerType)
                    ?? throw new JsonException("The answer is null.");
        }
        catch (JsonException ex)
        {
            throw new AnimazeException($"Animaze answered '{action}' in an unknown form.", ex)
            {
                Action = action,
            };
        }
    }

    private static AnimazeException Closed(Exception? cause) =>
        cause is null
            ? new("The connection to Animaze closed before it answered.")
            : new("The connection to Animaze is closed.", cause);

    [LoggerMessage(
        EventId = 2,
        Level = LogLevel.Warning,
        Message = "The connection to Animaze was lost."
    )]
    private static partial void LogConnectionLost(ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 3,
        Level = LogLevel.Warning,
        Message = "Animaze sent a message that cannot be read. It is ignored."
    )]
    private static partial void LogUnreadable(ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 4,
        Level = LogLevel.Debug,
        Message = "The connection to Animaze ended without a proper close."
    )]
    private static partial void LogCloseFailed(ILogger logger, Exception exception);

    private async Task WriteAsync(ReadOnlyMemory<byte> request, CancellationToken ct)
    {
        await _sending.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            // Canceling a send that has begun would end the whole connection, so only the wait before it is canceled.
            await _socket
                .SendAsync(request, WebSocketMessageType.Text, endOfMessage: true, _stop.Token)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
            when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException)
        {
            throw Closed(ex);
        }
        finally
        {
            _ = _sending.Release();
        }
    }

    private async Task CloseOutputAsync()
    {
        // Only this side's half of the close: an application that never answers must not hold the caller
        // (RFC 6455 section 7.1.1 lets a client end the connection once it has sent its Close frame).
        if (_socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
        {
            using CancellationTokenSource timeout = new(_closeTimeout, _options.TimeProvider);
            try
            {
                await _socket
                    .CloseOutputAsync(
                        WebSocketCloseStatus.NormalClosure,
                        statusDescription: null,
                        timeout.Token
                    )
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is WebSocketException or OperationCanceledException)
            {
                LogCloseFailed(_logger, ex);
            }
        }
    }

    private async Task ReceiveAsync()
    {
        // One buffer for all messages. A stream per message (WebSocketStream) would be no faster: the kind of a message
        // is read before its content, so all of it has to be in memory.
        ArrayBufferWriter<byte> message = new();
        try
        {
            while (
                await _socket
                    .ReceiveAsync(message.GetMemory(ReadSize), _stop.Token)
                    .ConfigureAwait(false)
                    is { MessageType: not WebSocketMessageType.Close } part
            )
            {
                message.Advance(part.Count);
                if (part.EndOfMessage)
                {
                    Dispatch(message.WrittenMemory);
                    message.ResetWrittenCount();
                }
            }

            await CloseOutputAsync().ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Deliberately not logged: the client was closed.
        }
        catch (WebSocketException ex)
        {
            LogConnectionLost(_logger, ex);
        }
        finally
        {
            // Set before the waiting requests are failed: a request that comes later sees it and fails itself.
            _hasEnded = true;
            foreach (TaskCompletionSource<byte[]> waiting in _waiting.Values)
            {
                _ = waiting.TrySetException(Closed(cause: null));
            }
        }
    }

    private void Dispatch(ReadOnlyMemory<byte> message)
    {
        try
        {
            MessageHeader? header = JsonSerializer.Deserialize(
                message.Span,
                AnimazeJsonContext.Default.MessageHeader
            );
            if (header is { Event: not null })
            {
                _onEvent(header, message);
            }
            else if (
                header is { Id: { } id }
                && _waiting.TryGetValue(id, out TaskCompletionSource<byte[]>? waiting)
            )
            {
                _ = waiting.TrySetResult(message.ToArray());
            }
        }
        catch (JsonException ex)
        {
            LogUnreadable(_logger, ex);
        }
    }
}
