namespace Animaze.Client;

/// <summary>An emote.</summary>
/// <param name="FriendlyName">The name to show.</param>
/// <param name="ItemName">The name <see cref="AnimazeClient.TriggerEmoteAsync"/> takes.</param>
public sealed record AnimazeEmote(string FriendlyName, string ItemName);
