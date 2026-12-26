using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The avatar follows the mouse.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
public sealed record FollowMouseCursor(bool IsEnabled)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<FollowMouseCursor>
{
    private const string BehaviorName = "Follow Mouse Cursor";

    static string IAnimazeOverride<FollowMouseCursor>.Name => BehaviorName;

    static JsonTypeInfo<FollowMouseCursor> IAnimazeOverride<FollowMouseCursor>.Json =>
        OverridesJsonContext.Default.FollowMouseCursor;
}
