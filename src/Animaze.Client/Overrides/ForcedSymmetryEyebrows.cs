using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>Both eyebrows move alike.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="Range">How much they are evened out. Null keeps the value as it is.</param>
public sealed record ForcedSymmetryEyebrows(bool IsEnabled, float? Range = null)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<ForcedSymmetryEyebrows>
{
    private const string BehaviorName = "Forced Symmetry Eyebrows";

    static string IAnimazeOverride<ForcedSymmetryEyebrows>.Name => BehaviorName;

    static JsonTypeInfo<ForcedSymmetryEyebrows> IAnimazeOverride<ForcedSymmetryEyebrows>.Json =>
        OverridesJsonContext.Default.ForcedSymmetryEyebrows;
}
