using System.Text.Json.Serialization;

namespace Animaze.Client;

/// <summary>A special action, pose or idle animation of the avatar.</summary>
/// <param name="Name">The name to show.</param>
/// <param name="Index">The number that starts it. The numbers of an avatar can have gaps.</param>
public sealed record AnimazeAnimation(
    [property: JsonPropertyName("animName")] string Name,
    int Index
);
