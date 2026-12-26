namespace Animaze.Client;

/// <summary>A quickscene: an avatar, scene and camera saved together. Quickscenes have no names.</summary>
/// <param name="Index">The number that loads it.</param>
/// <param name="Image">The picture Animaze shows for it, as an image file.</param>
public sealed record AnimazeQuickscene(int Index, ReadOnlyMemory<byte> Image);
