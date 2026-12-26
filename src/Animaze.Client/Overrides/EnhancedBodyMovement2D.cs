using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>A 2D avatar moves its body more.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
public sealed record EnhancedBodyMovement2D(bool IsEnabled)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<EnhancedBodyMovement2D>
{
    private const string BehaviorName = "Enhanced Body Movement 2D";

    static string IAnimazeOverride<EnhancedBodyMovement2D>.Name => BehaviorName;

    static JsonTypeInfo<EnhancedBodyMovement2D> IAnimazeOverride<EnhancedBodyMovement2D>.Json =>
        OverridesJsonContext.Default.EnhancedBodyMovement2D;
}
