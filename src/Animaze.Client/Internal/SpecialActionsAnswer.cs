using System.Collections.Immutable;

namespace Animaze.Client.Internal;

/// <summary>The special actions of the avatar.</summary>
internal sealed record SpecialActionsAnswer(ImmutableArray<AnimazeAnimation> SpecialActions);
