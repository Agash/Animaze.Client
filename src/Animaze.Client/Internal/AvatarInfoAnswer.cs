using System.Collections.Immutable;

namespace Animaze.Client.Internal;

/// <summary>The avatars that are loaded.</summary>
internal sealed record AvatarInfoAnswer(ImmutableArray<AnimazeAvatarInfo> Avatars);
