using System.Numerics;

namespace Animaze.Client;

/// <summary>Where the camera is, in the world and right-handed.</summary>
/// <param name="Position">The position.</param>
/// <param name="Rotation">The rotation.</param>
public sealed record CameraTransform(Vector3 Position, Quaternion Rotation);
