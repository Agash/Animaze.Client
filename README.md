# Animaze.Client

.NET client for the API of [Animaze](https://www.animaze.us/) by FaceRig: load avatars and scenes, play emotes,
poses and special actions, move the camera and the avatar, set overrides, talk to ChatPal, and hear when the avatar
changes. Every request and answer is typed. Native AOT compatible, for `net11.0` and `net10.0`.

## Install

```shell
dotnet add package Animaze.Client
dotnet add package Animaze.Client.DependencyInjection   # optional
```

Turn the API on in Animaze first: **Settings**, **Animaze API**, **Enabled**. It listens on port 9000 unless it is
changed there.

## Use

```csharp
using Animaze.Client;

await using AnimazeClient animaze = new();
animaze.AvatarChanged += (_, e) => Console.WriteLine($"The avatar is now {e.AvatarName}.");
await animaze.ConnectAsync();

foreach (AnimazeEmote emote in await animaze.GetEmotesAsync())
{
    Console.WriteLine($"{emote.FriendlyName}: {emote.ItemName}");
}

await animaze.TriggerEmoteAsync("Emote_Alarm");
```

A request that Animaze refuses, does not answer in time, or cannot get throws an `AnimazeException`. Its `Action` is
set when Animaze did answer.

| What | Methods |
|---|---|
| Avatars | `GetAvatarsAsync`, `LoadAvatarAsync`, `GetLoadedAvatarsAsync` |
| Scenes | `GetScenesAsync`, `LoadSceneAsync`, `GetLoadedSceneAsync` |
| Quickscenes | `GetQuickscenesAsync`, `LoadQuicksceneAsync`, `SaveQuicksceneAsync` |
| Emotes | `GetEmotesAsync`, `TriggerEmoteAsync` |
| Special actions | `GetSpecialActionsAsync`, `TriggerSpecialActionAsync` |
| Poses | `GetPosesAsync`, `TriggerPoseAsync` |
| Idle animations | `GetIdleAnimationsAsync`, `SetIdleAnimationAsync` |
| Place and size | `GetAvatarTransformAsync`, `SetAvatarTransformAsync` |
| Camera | `GetCameraTransformAsync`, `SetCameraTransformAsync`, `GetCameraFieldOfViewAsync`, `SetCameraFieldOfViewAsync` |
| Overrides | `GetOverrideAsync`, `SetOverrideAsync` |
| ChatPal | `SendChatPalMessageAsync`, `SpeakAsync` |
| Others | `GetItemIconAsync`, `SetBroadcastAsync` (the virtual camera), `CalibrateTrackerAsync` |

### Moving

Positions and rotations are `System.Numerics` types. Change what should move and keep the rest:

```csharp
AvatarTransform avatar = await animaze.GetAvatarTransformAsync();
await animaze.SetAvatarTransformAsync(avatar with { Scale = avatar.Scale * 1.5f });
```

Every avatar has another size from the start, so multiply the one you read.

### What Animaze gets wrong

This was seen in version 1.27 from Steam.

- An emote it does not have crashes it, and an unknown avatar or scene leaves it on its loading screen until it is
  restarted. The client asks for the item first and throws instead.
- `GetAvatarsAsync` and `GetScenesAsync` are empty until the Avatars and Backgrounds panels were opened once since Animaze
  started. Loading by name works before that.
- `AvatarChanged` never comes. Compare `GetLoadedAvatarsAsync` now and then to notice another avatar.
- A new quickscene needs a name, which only Animaze itself can give it. `SaveQuicksceneAsync` saves over one that is
  there and throws for an empty slot, where Animaze confirms and saves nothing.
- An action it does not know gets no answer, so such a request ends with the timeout.

### Overrides

Each override is a record in `Animaze.Client.Overrides` with its own settings. A setting left out stays as it is.

```csharp
using Animaze.Client.Overrides;

await animaze.SetOverrideAsync(new AutoBlink(IsEnabled: true, Frequency: 0.5f));
SoundToMouthOpen mouth = await animaze.GetOverrideAsync<SoundToMouthOpen>();
```

### Connection

The client does not connect again by itself. `Disconnected` occurs when the connection ends, and `ConnectAsync` opens a
new one:

```csharp
animaze.Disconnected += (_, _) => Console.WriteLine("Animaze is gone.");
```

### Actions of newer versions

`SendAsync` sends an action the client has no method for, with the types of your own source-generated JSON context.
`UnknownEventReceived` passes on the events it does not know.

## Dependency injection

```csharp
using Animaze.Client.DependencyInjection;

services.AddAnimazeClient(options => options.Endpoint = new Uri("ws://192.168.1.20:9000"));
```

This registers one `AnimazeClient` for the whole application.

## Source

The client follows Holotech Studios'
[API reference](https://holotechconfluence.atlassian.net/wiki/spaces/HD/pages/157941761/Animaze+API). It
is tested against Animaze from Steam; where Animaze and its reference differ, the client follows Animaze.

## License

[MIT](LICENSE.txt). Animaze is a product of Holotech Studios; this project is not affiliated with it.
