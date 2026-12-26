using System.Numerics;

namespace Animaze.Client;

/// <summary>Where the avatar is and how large, in the world and right-handed.</summary>
/// <param name="Position">The position.</param>
/// <param name="Rotation">The rotation.</param>
/// <param name="Scale">The size, where 1 is the avatar's own.</param>
public sealed record AvatarTransform(Vector3 Position, Quaternion Rotation, float Scale = 1);
