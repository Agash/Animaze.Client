using System.Text.Json.Serialization;

namespace Animaze.Client.Overrides;

/// <summary>A behavior of the avatar that is switched on or off apart from the tracking, with its settings.</summary>
/// <param name="Behavior">The name Animaze gives it.</param>
/// <param name="IsEnabled">Whether it is on.</param>
public closed record AnimazeOverride(
    string Behavior,
    [property: JsonPropertyName("value")] bool IsEnabled
);
