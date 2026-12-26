using System.Text.Json;
using System.Text.Json.Serialization;
using Animaze.Client.Overrides;

namespace Animaze.Client.Internal;

/// <summary>How the overrides are written and read.</summary>
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    AllowDuplicateProperties = false,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    NumberHandling = JsonNumberHandling.Strict,
    PropertyNameCaseInsensitive = false,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true
)]
[JsonSerializable(typeof(FollowMouseCursor))]
[JsonSerializable(typeof(MouseKeyboardBehavior))]
[JsonSerializable(typeof(TrackedBlinking))]
[JsonSerializable(typeof(AutoBlink))]
[JsonSerializable(typeof(LookAtCamera))]
[JsonSerializable(typeof(LookAtCameraHead))]
[JsonSerializable(typeof(CrossEyes))]
[JsonSerializable(typeof(PupilBehavior))]
[JsonSerializable(typeof(ForcedSymmetryEyebrows))]
[JsonSerializable(typeof(ForcedSymmetryEyelids))]
[JsonSerializable(typeof(ForcedSymmetryMouth))]
[JsonSerializable(typeof(EnhancedBodyMovement2D))]
[JsonSerializable(typeof(EnhancedBodyMovement3D))]
[JsonSerializable(typeof(ExtremeHeadAnglesAttenuation))]
[JsonSerializable(typeof(SoundToMouthOpen))]
[JsonSerializable(typeof(AlternateLipsyncRetargeting))]
[JsonSerializable(typeof(IdleIntensity))]
[JsonSerializable(typeof(InferredBodyYawMovement))]
[JsonSerializable(typeof(BreathingBehavior))]
internal sealed partial class OverridesJsonContext : JsonSerializerContext;
