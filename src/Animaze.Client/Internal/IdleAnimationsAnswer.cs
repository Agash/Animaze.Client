using System.Collections.Immutable;

namespace Animaze.Client.Internal;

/// <summary>The idle animations of the avatar.</summary>
internal sealed record IdleAnimationsAnswer(ImmutableArray<AnimazeAnimation> IdleList);
