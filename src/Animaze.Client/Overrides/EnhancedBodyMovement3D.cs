using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>A 3D avatar moves its body more.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
public sealed record EnhancedBodyMovement3D(bool IsEnabled)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<EnhancedBodyMovement3D>
{
    private const string BehaviorName = "Enhanced Body Movement 3D";

    static string IAnimazeOverride<EnhancedBodyMovement3D>.Name => BehaviorName;

    static JsonTypeInfo<EnhancedBodyMovement3D> IAnimazeOverride<EnhancedBodyMovement3D>.Json =>
        OverridesJsonContext.Default.EnhancedBodyMovement3D;
}
