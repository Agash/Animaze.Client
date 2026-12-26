using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>Both eyelids move alike.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="Range">How much they are evened out. Null keeps the value as it is.</param>
public sealed record ForcedSymmetryEyelids(bool IsEnabled, float? Range = null)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<ForcedSymmetryEyelids>
{
    private const string BehaviorName = "Forced Symmetry Eyelids";

    static string IAnimazeOverride<ForcedSymmetryEyelids>.Name => BehaviorName;

    static JsonTypeInfo<ForcedSymmetryEyelids> IAnimazeOverride<ForcedSymmetryEyelids>.Json =>
        OverridesJsonContext.Default.ForcedSymmetryEyelids;
}
