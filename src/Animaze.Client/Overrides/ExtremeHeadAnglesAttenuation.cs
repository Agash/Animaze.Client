using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The tracking is calmed when the head is turned far.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="Range">
/// How far the head turns before it is. Null keeps the value as it is, and is what Animaze gives when asked: it leaves
/// this one out of its answer.
/// </param>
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

    // Animaze answers with the second setting under the name of the first, and with zero for the second.
    static ExtremeHeadAnglesAttenuation IAnimazeOverride<ExtremeHeadAnglesAttenuation>.Correct(
        ExtremeHeadAnglesAttenuation answer
    ) =>
        answer.MaxSmoothingValue is 0
            ? answer with
            {
                Range = null,
                MaxSmoothingValue = answer.Range,
            }
            : answer;
}
