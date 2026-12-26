using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;
using Animaze.Client.Overrides;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Animaze.Client;

/// <summary>
/// Controls Animaze through its API, which is off until it is enabled in Animaze under Settings, Animaze API. The client
/// can be used from several threads at once. Every request throws an <see cref="AnimazeException"/> when Animaze refuses
/// it, does not answer in time, or is not connected.
/// </summary>
/// <param name="options">Where Animaze listens, and how long to wait for it.</param>
/// <param name="logger">The logger.</param>
public sealed partial class AnimazeClient(
    AnimazeClientOptions? options = null,
    ILogger<AnimazeClient>? logger = null
) : IAsyncDisposable
{
    private readonly AnimazeClientOptions _options = options ?? new();
    private readonly ILogger _logger = logger ?? NullLogger<AnimazeClient>.Instance;

    [SuppressMessage(
        "Usage",
        "CA2213",
        Justification = "Holds nothing to free while its wait handle is unused, and a caller may still release it."
    )]
    private readonly SemaphoreSlim _changing = new(1, 1);
    private AnimazeConnection? _connection;
    private bool _isDisposed;

    /// <summary>Occurs when another avatar was loaded, in Animaze or through its API.</summary>
    public event EventHandler<AvatarChangedEventArgs>? AvatarChanged;

    /// <summary>Occurs when ChatPal starts to speak. Animaze may say so up to a second early.</summary>
    public event EventHandler? ChatPalSpeechStarted;

    /// <summary>Occurs when ChatPal has spoken. Animaze may say so up to a second late.</summary>
    public event EventHandler? ChatPalSpeechEnded;

    /// <summary>Occurs when Animaze sends an event none of the others is for.</summary>
    public event EventHandler<UnknownEventReceivedEventArgs>? UnknownEventReceived;

    /// <summary>Occurs when a connection has ended, whichever side ended it.</summary>
    public event EventHandler? Disconnected;

    /// <summary>Gets a value indicating whether Animaze is connected.</summary>
    public bool IsConnected => _connection is { Completion.IsCompleted: false };

    /// <summary>Connects to Animaze. Does nothing when it is connected already.</summary>
    /// <param name="ct">Cancels the connecting.</param>
    /// <returns>A task that ends when Animaze is connected.</returns>
    /// <exception cref="AnimazeException">Animaze is not running, or its API is not enabled.</exception>
    public async Task ConnectAsync(CancellationToken ct = default)
    {
        await _changing.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            if (IsConnected)
            {
                return;
            }

            await CloseAsync().ConfigureAwait(false);
            _connection = await AnimazeConnection
                .OpenAsync(_options, _logger, OnEvent, ct)
                .ConfigureAwait(false);
            LogConnected(_logger, _options.Endpoint);
            _ = ReportEndAsync(_connection);
        }
        finally
        {
            _ = _changing.Release();
        }
    }

    /// <summary>Closes the connection. <see cref="ConnectAsync"/> opens a new one.</summary>
    /// <param name="ct">Cancels the wait for a connecting that is under way.</param>
    /// <returns>A task that ends when the connection is closed.</returns>
    public async Task DisconnectAsync(CancellationToken ct = default)
    {
        await _changing.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await CloseAsync().ConfigureAwait(false);
        }
        finally
        {
            _ = _changing.Release();
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await _changing.WaitAsync().ConfigureAwait(false);
        try
        {
            _isDisposed = true;
            await CloseAsync().ConfigureAwait(false);
        }
        finally
        {
            _ = _changing.Release();
        }
    }

    /// <summary>Sends an action this client has no method for, such as one of a newer Animaze.</summary>
    /// <typeparam name="TArguments">The type of the arguments, which becomes a JSON object.</typeparam>
    /// <typeparam name="TAnswer">The type to read the answer as.</typeparam>
    /// <param name="action">The action's name.</param>
    /// <param name="arguments">Its arguments.</param>
    /// <param name="argumentsType">How to write the arguments, from a source-generated JSON context.</param>
    /// <param name="answerType">How to read the answer, from a source-generated JSON context.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The answer.</returns>
    public Task<TAnswer> SendAsync<TArguments, TAnswer>(
        string action,
        TArguments arguments,
        JsonTypeInfo<TArguments> argumentsType,
        JsonTypeInfo<TAnswer> answerType,
        CancellationToken ct = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(argumentsType);
        ArgumentNullException.ThrowIfNull(answerType);
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return _connection is { Completion.IsCompleted: false } connection
            ? connection.SendAsync(action, arguments, argumentsType, answerType, ct)
            : throw new AnimazeException("Animaze is not connected.");
    }

    /// <summary>Gets the avatars that can be loaded.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>Their names.</returns>
    public async Task<ImmutableArray<string>> GetAvatarsAsync(CancellationToken ct = default) =>
        (
            await GetAsync("GetAvatars", AnimazeJsonContext.Default.AvatarsAnswer, ct)
                .ConfigureAwait(false)
        ).Avatars;

    /// <summary>Loads an avatar.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task LoadAvatarAsync(string name, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(name);
        return DoAsync("LoadAvatar", new(name), AnimazeJsonContext.Default.NameArguments, ct);
    }

    /// <summary>Gets the avatars that are loaded. In Animaze Rooms there can be several.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The avatars.</returns>
    /// <remarks>Only newer versions of Animaze have it; older ones refuse it.</remarks>
    public async Task<ImmutableArray<AnimazeAvatarInfo>> GetLoadedAvatarsAsync(
        CancellationToken ct = default
    ) =>
        (
            await GetAsync("GetCurrentAvatarInfo", AnimazeJsonContext.Default.AvatarInfoAnswer, ct)
                .ConfigureAwait(false)
        ).Avatars;

    /// <summary>Gets the scenes that can be loaded.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>Their names.</returns>
    public async Task<ImmutableArray<string>> GetScenesAsync(CancellationToken ct = default) =>
        (
            await GetAsync("GetScenes", AnimazeJsonContext.Default.ScenesAnswer, ct)
                .ConfigureAwait(false)
        ).Scenes;

    /// <summary>Loads a scene.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task LoadSceneAsync(string name, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(name);
        return DoAsync("LoadScene", new(name), AnimazeJsonContext.Default.NameArguments, ct);
    }

    /// <summary>Gets the scene that is loaded.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The scene.</returns>
    /// <remarks>Only newer versions of Animaze have it; older ones refuse it.</remarks>
    public Task<AnimazeSceneInfo> GetLoadedSceneAsync(CancellationToken ct = default) =>
        GetAsync("GetCurrentSceneInfo", AnimazeJsonContext.Default.AnimazeSceneInfo, ct);

    /// <summary>Gets the quickscenes.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The quickscenes with their pictures.</returns>
    public async Task<ImmutableArray<AnimazeQuickscene>> GetQuickscenesAsync(
        CancellationToken ct = default
    ) =>
        (
            await GetAsync("GetQuickscenes", AnimazeJsonContext.Default.QuickscenesAnswer, ct)
                .ConfigureAwait(false)
        ).Quickslots;

    /// <summary>Loads a quickscene.</summary>
    /// <param name="index">Its number.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task LoadQuicksceneAsync(int index, CancellationToken ct = default) =>
        DoAsync("LoadQuickscene", new(index), AnimazeJsonContext.Default.IndexArguments, ct);

    /// <summary>Saves the avatar, scene, camera and voice effects of now as a quickscene.</summary>
    /// <param name="index">The number to save it under.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task SaveQuicksceneAsync(int index, CancellationToken ct = default) =>
        DoAsync("SaveQuickscene", new(index), AnimazeJsonContext.Default.IndexArguments, ct);

    /// <summary>Gets the icon of an avatar, scene, prop, emote, voice effect or any other item.</summary>
    /// <param name="name">The item's name.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The icon, as an image file.</returns>
    public async Task<ReadOnlyMemory<byte>> GetItemIconAsync(
        string name,
        CancellationToken ct = default
    )
    {
        ArgumentNullException.ThrowIfNull(name);
        IconAnswer answer = await SendAsync(
                "GetItemIcon",
                new(name),
                AnimazeJsonContext.Default.NameArguments,
                AnimazeJsonContext.Default.IconAnswer,
                ct
            )
            .ConfigureAwait(false);
        return answer.Image;
    }

    /// <summary>Gets the emotes.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The emotes.</returns>
    public async Task<ImmutableArray<AnimazeEmote>> GetEmotesAsync(
        CancellationToken ct = default
    ) =>
        (
            await GetAsync("GetEmotes", AnimazeJsonContext.Default.EmotesAnswer, ct)
                .ConfigureAwait(false)
        ).Emotes;

    /// <summary>Plays an emote.</summary>
    /// <param name="itemName">Its item name.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task TriggerEmoteAsync(string itemName, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(itemName);
        return DoAsync(
            "TriggerEmote",
            new(itemName),
            AnimazeJsonContext.Default.EmoteArguments,
            ct
        );
    }

    /// <summary>Gets the special actions of the loaded avatar.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The special actions.</returns>
    public async Task<ImmutableArray<AnimazeAnimation>> GetSpecialActionsAsync(
        CancellationToken ct = default
    ) =>
        (
            await GetAsync("GetSpecialActions", AnimazeJsonContext.Default.SpecialActionsAnswer, ct)
                .ConfigureAwait(false)
        ).SpecialActions;

    /// <summary>Plays a special action of the loaded avatar.</summary>
    /// <param name="index">Its number.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task TriggerSpecialActionAsync(int index, CancellationToken ct = default) =>
        DoAsync("TriggerSpecialAction", new(index), AnimazeJsonContext.Default.IndexArguments, ct);

    /// <summary>Gets the poses of the loaded avatar.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The poses.</returns>
    public async Task<ImmutableArray<AnimazeAnimation>> GetPosesAsync(
        CancellationToken ct = default
    ) =>
        (
            await GetAsync("GetPoses", AnimazeJsonContext.Default.PosesAnswer, ct)
                .ConfigureAwait(false)
        ).PoseList;

    /// <summary>Puts the loaded avatar in a pose.</summary>
    /// <param name="index">The pose's number.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task TriggerPoseAsync(int index, CancellationToken ct = default) =>
        DoAsync("TriggerPose", new(index), AnimazeJsonContext.Default.IndexArguments, ct);

    /// <summary>Gets the idle animations of the loaded avatar.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The idle animations.</returns>
    public async Task<ImmutableArray<AnimazeAnimation>> GetIdleAnimationsAsync(
        CancellationToken ct = default
    ) =>
        (
            await GetAsync("GetIdleAnims", AnimazeJsonContext.Default.IdleAnimationsAnswer, ct)
                .ConfigureAwait(false)
        ).IdleList;

    /// <summary>Chooses the idle animation of the loaded avatar.</summary>
    /// <param name="index">Its number.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task SetIdleAnimationAsync(int index, CancellationToken ct = default) =>
        DoAsync("TriggerIdle", new(index), AnimazeJsonContext.Default.IndexArguments, ct);

    /// <summary>Gets where the avatar is and how large.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The transform.</returns>
    public Task<AvatarTransform> GetAvatarTransformAsync(CancellationToken ct = default) =>
        GetAsync("GetAvatarTransform", AnimazeJsonContext.Default.AvatarTransform, ct);

    /// <summary>Moves, turns and resizes the avatar.</summary>
    /// <param name="transform">Where to put it.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task SetAvatarTransformAsync(AvatarTransform transform, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transform);
        return DoAsync(
            "SetAvatarTransform",
            transform,
            AnimazeJsonContext.Default.AvatarTransform,
            ct
        );
    }

    /// <summary>Gets where the camera is.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The transform.</returns>
    public Task<CameraTransform> GetCameraTransformAsync(CancellationToken ct = default) =>
        GetAsync("GetCameraTransform", AnimazeJsonContext.Default.CameraTransform, ct);

    /// <summary>Moves and turns the camera.</summary>
    /// <param name="transform">Where to put it.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task SetCameraTransformAsync(CameraTransform transform, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(transform);
        return DoAsync(
            "SetCameraTransform",
            transform,
            AnimazeJsonContext.Default.CameraTransform,
            ct
        );
    }

    /// <summary>Gets the field of view of the camera.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The field of view in degrees.</returns>
    public async Task<float> GetCameraFieldOfViewAsync(CancellationToken ct = default) =>
        (
            await GetAsync("GetCameraFov", AnimazeJsonContext.Default.FieldOfView, ct)
                .ConfigureAwait(false)
        ).Fov;

    /// <summary>Sets the field of view of the camera.</summary>
    /// <param name="degrees">The field of view in degrees.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task SetCameraFieldOfViewAsync(float degrees, CancellationToken ct = default) =>
        DoAsync("SetCameraFov", new(degrees), AnimazeJsonContext.Default.FieldOfView, ct);

    /// <summary>Gets whether an override is on, and its settings.</summary>
    /// <typeparam name="TOverride">Which override.</typeparam>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The override as it is now.</returns>
    public Task<TOverride> GetOverrideAsync<TOverride>(CancellationToken ct = default)
        where TOverride : AnimazeOverride, IAnimazeOverride<TOverride> =>
        SendAsync(
            "GetOverride",
            new(TOverride.Name),
            AnimazeJsonContext.Default.BehaviorArguments,
            TOverride.Json,
            ct
        );

    /// <summary>Switches an override of the loaded avatar on or off, and changes its settings.</summary>
    /// <typeparam name="TOverride">The override.</typeparam>
    /// <param name="value">The override as it should be.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task SetOverrideAsync<TOverride>(TOverride value, CancellationToken ct = default)
        where TOverride : AnimazeOverride, IAnimazeOverride<TOverride>
    {
        ArgumentNullException.ThrowIfNull(value);
        return DoAsync("SetOverride", value, TOverride.Json, ct);
    }

    /// <summary>Turns the virtual camera on or off.</summary>
    /// <param name="isOn">Whether it is on.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task SetBroadcastAsync(bool isOn, CancellationToken ct = default) =>
        DoAsync("Broadcast", new(isOn), AnimazeJsonContext.Default.ToggleArguments, ct);

    /// <summary>Calibrates the tracking to the person as they sit now.</summary>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task CalibrateTrackerAsync(CancellationToken ct = default) =>
        DoAsync("CalibrateTracker", new(), AnimazeJsonContext.Default.Nothing, ct);

    /// <summary>Sends a message to ChatPal, Animaze's conversational AI. The avatar speaks the reply.</summary>
    /// <param name="message">The message.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>The reply, which is empty when Animaze gives none.</returns>
    public async Task<string> SendChatPalMessageAsync(
        string message,
        CancellationToken ct = default
    )
    {
        ArgumentNullException.ThrowIfNull(message);
        ChatPalAnswer answer = await SendAsync(
                "ChatbotSendMessage",
                new(message),
                AnimazeJsonContext.Default.MessageArguments,
                AnimazeJsonContext.Default.ChatPalAnswer,
                ct
            )
            .ConfigureAwait(false);
        return answer.Response ?? string.Empty;
    }

    /// <summary>Has the avatar speak a text word for word, in the voice of ChatPal.</summary>
    /// <param name="text">The text.</param>
    /// <param name="ct">Cancels the wait for the answer.</param>
    /// <returns>A task that ends when Animaze has confirmed it.</returns>
    public Task SpeakAsync(string text, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        return SendChatPalMessageAsync("-echo " + text, ct);
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Connected to Animaze at {Endpoint}."
    )]
    private static partial void LogConnected(ILogger logger, Uri endpoint);

    [LoggerMessage(
        EventId = 5,
        Level = LogLevel.Error,
        Message = "A handler of the event {EventName} failed."
    )]
    private static partial void LogHandlerFailed(
        ILogger logger,
        string eventName,
        Exception exception
    );

    private Task<TAnswer> GetAsync<TAnswer>(
        string action,
        JsonTypeInfo<TAnswer> answerType,
        CancellationToken ct
    ) => SendAsync(action, new Nothing(), AnimazeJsonContext.Default.Nothing, answerType, ct);

    private Task<Nothing> DoAsync<TArguments>(
        string action,
        TArguments arguments,
        JsonTypeInfo<TArguments> argumentsType,
        CancellationToken ct
    ) => SendAsync(action, arguments, argumentsType, AnimazeJsonContext.Default.Nothing, ct);

    private async Task CloseAsync()
    {
        if (_connection is { } connection)
        {
            _connection = null;
            await connection.DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task ReportEndAsync(AnimazeConnection connection)
    {
        await connection.Completion.ConfigureAwait(false);
        Raise(nameof(Disconnected), () => Disconnected?.Invoke(this, EventArgs.Empty));
    }

    private void OnEvent(MessageHeader header, ReadOnlyMemory<byte> message)
    {
        string name = header.Event ?? string.Empty;
        switch (name)
        {
            case "AvatarChanged" when header.NewAvatar is { } avatar:
                Raise(name, () => AvatarChanged?.Invoke(this, new(avatar)));
                break;
            case "ChatbotSpeechStarted":
                Raise(name, () => ChatPalSpeechStarted?.Invoke(this, EventArgs.Empty));
                break;
            case "ChatbotSpeechEnded":
                Raise(name, () => ChatPalSpeechEnded?.Invoke(this, EventArgs.Empty));
                break;
            default:
                var element = JsonElement.Parse(message.Span);
                Raise(name, () => UnknownEventReceived?.Invoke(this, new(name, element)));
                break;
        }
    }

    [SuppressMessage(
        "Design",
        "CA1031",
        Justification = "The application's handlers can throw anything, which must not end the connection."
    )]
    private void Raise(string eventName, Action raise)
    {
        try
        {
            raise();
        }
        catch (Exception ex)
        {
            LogHandlerFailed(_logger, eventName, ex);
        }
    }
}
