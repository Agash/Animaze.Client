using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>Both halves of the mouth move alike.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="Range">How much they are evened out. Null keeps the value as it is.</param>
public sealed record ForcedSymmetryMouth(bool IsEnabled, float? Range = null)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<ForcedSymmetryMouth>
{
    private const string BehaviorName = "Forced Symmetry Mouth";

    static string IAnimazeOverride<ForcedSymmetryMouth>.Name => BehaviorName;

    static JsonTypeInfo<ForcedSymmetryMouth> IAnimazeOverride<ForcedSymmetryMouth>.Json =>
        OverridesJsonContext.Default.ForcedSymmetryMouth;
}
