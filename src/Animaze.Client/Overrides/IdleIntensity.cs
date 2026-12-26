using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The strength of the idle animation is set.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="Intensity">The strength. Null keeps the value as it is.</param>
public sealed record IdleIntensity(bool IsEnabled, float? Intensity = null)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<IdleIntensity>
{
    private const string BehaviorName = "Idle Intensity";

    static string IAnimazeOverride<IdleIntensity>.Name => BehaviorName;

    static JsonTypeInfo<IdleIntensity> IAnimazeOverride<IdleIntensity>.Json =>
        OverridesJsonContext.Default.IdleIntensity;
}
