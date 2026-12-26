using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The avatar can cross its eyes.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
public sealed record CrossEyes(bool IsEnabled)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<CrossEyes>
{
    private const string BehaviorName = "Cross Eyes";

    static string IAnimazeOverride<CrossEyes>.Name => BehaviorName;

    static JsonTypeInfo<CrossEyes> IAnimazeOverride<CrossEyes>.Json =>
        OverridesJsonContext.Default.CrossEyes;
}
