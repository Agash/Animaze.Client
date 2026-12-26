using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The avatar's head turns to the camera.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
public sealed record LookAtCameraHead(bool IsEnabled)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<LookAtCameraHead>
{
    private const string BehaviorName = "Look At Camera Head";

    static string IAnimazeOverride<LookAtCameraHead>.Name => BehaviorName;

    static JsonTypeInfo<LookAtCameraHead> IAnimazeOverride<LookAtCameraHead>.Json =>
        OverridesJsonContext.Default.LookAtCameraHead;
}
