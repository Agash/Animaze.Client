using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The avatar breathes.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="Amplitude">How deeply. Null keeps the value as it is.</param>
/// <param name="Frequency">How often. Null keeps the value as it is.</param>
public sealed record BreathingBehavior(
    bool IsEnabled,
    float? Amplitude = null,
    float? Frequency = null
) : AnimazeOverride(BehaviorName, IsEnabled), IAnimazeOverride<BreathingBehavior>
{
    private const string BehaviorName = "Breathing Behavior";

    static string IAnimazeOverride<BreathingBehavior>.Name => BehaviorName;

    static JsonTypeInfo<BreathingBehavior> IAnimazeOverride<BreathingBehavior>.Json =>
        OverridesJsonContext.Default.BreathingBehavior;
}
