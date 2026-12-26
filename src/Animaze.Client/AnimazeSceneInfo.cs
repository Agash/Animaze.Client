namespace Animaze.Client;

/// <summary>The loaded scene.</summary>
/// <param name="ItemName">The name <see cref="AnimazeClient.LoadSceneAsync"/> takes.</param>
/// <param name="FriendlyName">The name to show.</param>
/// <param name="Description">What Animaze says about it.</param>
public sealed record AnimazeSceneInfo(
    string ItemName,
    string FriendlyName,
    string? Description = null
);
