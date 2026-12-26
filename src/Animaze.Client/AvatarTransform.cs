using System.Numerics;

namespace Animaze.Client;

/// <summary>Where the avatar is and how large, in the world and right-handed.</summary>
/// <param name="Position">The position.</param>
/// <param name="Rotation">The rotation.</param>
/// <param name="Scale">
/// The size. Every avatar has another one from the start, from 0.0015 to 0.1 for those that come with Animaze: multiply
/// what you read.
/// </param>
public sealed record AvatarTransform(Vector3 Position, Quaternion Rotation, float Scale);
