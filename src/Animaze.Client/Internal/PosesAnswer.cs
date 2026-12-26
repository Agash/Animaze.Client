using System.Collections.Immutable;

namespace Animaze.Client.Internal;

/// <summary>The poses of the avatar.</summary>
internal sealed record PosesAnswer(ImmutableArray<AnimazeAnimation> PoseList);
