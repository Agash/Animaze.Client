using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The avatar's pupils change their size.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="Frequency">How often they do. Null keeps the value as it is.</param>
public sealed record PupilBehavior(bool IsEnabled, float? Frequency = null)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<PupilBehavior>
{
    private const string BehaviorName = "Pupil Behavior";

    static string IAnimazeOverride<PupilBehavior>.Name => BehaviorName;

    static JsonTypeInfo<PupilBehavior> IAnimazeOverride<PupilBehavior>.Json =>
        OverridesJsonContext.Default.PupilBehavior;
}
