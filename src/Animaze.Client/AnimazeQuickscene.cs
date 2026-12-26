namespace Animaze.Client;

/// <summary>A quickscene: an avatar, scene and camera saved together.</summary>
/// <param name="Index">The number that loads it, one less than the slot number Animaze shows.</param>
/// <param name="Name">The name the user gave it, or null when Animaze does not tell it.</param>
/// <param name="Image">The picture Animaze shows for it, as an image file. Empty when Animaze sends none.</param>
public sealed record AnimazeQuickscene(
    int Index,
    string? Name = null,
    ReadOnlyMemory<byte> Image = default
);
