using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The avatar's eyes look at the camera.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="Range">How far they turn for it. Null keeps the value as it is.</param>
public sealed record LookAtCamera(bool IsEnabled, float? Range = null)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<LookAtCamera>
{
    private const string BehaviorName = "Look At Camera";

    static string IAnimazeOverride<LookAtCamera>.Name => BehaviorName;

    static JsonTypeInfo<LookAtCamera> IAnimazeOverride<LookAtCamera>.Json =>
        OverridesJsonContext.Default.LookAtCamera;
}
