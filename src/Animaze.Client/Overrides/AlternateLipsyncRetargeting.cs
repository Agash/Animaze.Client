using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The lips follow the voice in another way.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
public sealed record AlternateLipsyncRetargeting(bool IsEnabled)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<AlternateLipsyncRetargeting>
{
    private const string BehaviorName = "Alternate lipsync Retargeting";

    static string IAnimazeOverride<AlternateLipsyncRetargeting>.Name => BehaviorName;

    static JsonTypeInfo<AlternateLipsyncRetargeting> IAnimazeOverride<AlternateLipsyncRetargeting>.Json =>
        OverridesJsonContext.Default.AlternateLipsyncRetargeting;
}
