using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The avatar blinks when the person does.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
public sealed record TrackedBlinking(bool IsEnabled)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<TrackedBlinking>
{
    private const string BehaviorName = "Tracked Blinking";

    static string IAnimazeOverride<TrackedBlinking>.Name => BehaviorName;

    static JsonTypeInfo<TrackedBlinking> IAnimazeOverride<TrackedBlinking>.Json =>
        OverridesJsonContext.Default.TrackedBlinking;
}
