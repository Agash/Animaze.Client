using System.Text.Json;
using System.Text.Json.Serialization;

namespace Animaze.Client.Internal;

/// <summary>How the messages are written and read.</summary>
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    AllowDuplicateProperties = false,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    NumberHandling = JsonNumberHandling.Strict,
    PropertyNameCaseInsensitive = false,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    Converters = [typeof(Vector3Converter), typeof(QuaternionConverter)]
)]
[JsonSerializable(typeof(MessageHeader))]
[JsonSerializable(typeof(JsonElement))]
[JsonSerializable(typeof(AvatarInfoAnswer))]
[JsonSerializable(typeof(AvatarsAnswer))]
[JsonSerializable(typeof(BehaviorArguments))]
[JsonSerializable(typeof(ChatPalAnswer))]
[JsonSerializable(typeof(EmoteArguments))]
[JsonSerializable(typeof(EmotesAnswer))]
[JsonSerializable(typeof(FieldOfView))]
[JsonSerializable(typeof(IconAnswer))]
[JsonSerializable(typeof(IdleAnimationsAnswer))]
[JsonSerializable(typeof(IndexArguments))]
[JsonSerializable(typeof(MessageArguments))]
[JsonSerializable(typeof(NameArguments))]
[JsonSerializable(typeof(Nothing))]
[JsonSerializable(typeof(PosesAnswer))]
[JsonSerializable(typeof(QuickscenesAnswer))]
[JsonSerializable(typeof(ScenesAnswer))]
[JsonSerializable(typeof(SpecialActionsAnswer))]
[JsonSerializable(typeof(ToggleArguments))]
[JsonSerializable(typeof(AnimazeSceneInfo))]
[JsonSerializable(typeof(CameraTransform))]
[JsonSerializable(typeof(AvatarTransform))]
internal sealed partial class AnimazeJsonContext : JsonSerializerContext;
