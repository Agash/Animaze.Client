using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The tracking is calmed when the head is turned far.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="Range">How far the head turns before it is. Null keeps the value as it is.</param>
/// <param name="MaxSmoothingValue">How much it is calmed at most. Null keeps the value as it is.</param>
public sealed record ExtremeHeadAnglesAttenuation(
    bool IsEnabled,
    float? Range = null,
    float? MaxSmoothingValue = null
) : AnimazeOverride(BehaviorName, IsEnabled), IAnimazeOverride<ExtremeHeadAnglesAttenuation>
{
    private const string BehaviorName = "Extreme Head Angles Attenuation";

    static string IAnimazeOverride<ExtremeHeadAnglesAttenuation>.Name => BehaviorName;

    static JsonTypeInfo<ExtremeHeadAnglesAttenuation> IAnimazeOverride<ExtremeHeadAnglesAttenuation>.Json =>
        OverridesJsonContext.Default.ExtremeHeadAnglesAttenuation;
}
