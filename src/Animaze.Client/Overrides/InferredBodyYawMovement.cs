using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The body turns along with the head.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="NeutralZoneSize">How far the head turns before the body does. Null keeps the value as it is.</param>
/// <param name="MovementSmoothing">How smoothly the body turns. Null keeps the value as it is.</param>
/// <param name="HeadYawWeight">How strongly the head turns the body. Null keeps the value as it is.</param>
public sealed record InferredBodyYawMovement(
    bool IsEnabled,
    float? NeutralZoneSize = null,
    float? MovementSmoothing = null,
    float? HeadYawWeight = null
) : AnimazeOverride(BehaviorName, IsEnabled), IAnimazeOverride<InferredBodyYawMovement>
{
    private const string BehaviorName = "Inferred Body Yaw Movement";

    static string IAnimazeOverride<InferredBodyYawMovement>.Name => BehaviorName;

    static JsonTypeInfo<InferredBodyYawMovement> IAnimazeOverride<InferredBodyYawMovement>.Json =>
        OverridesJsonContext.Default.InferredBodyYawMovement;
}
