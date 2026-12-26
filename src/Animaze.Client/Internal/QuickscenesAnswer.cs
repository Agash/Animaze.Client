using System.Collections.Immutable;

namespace Animaze.Client.Internal;

/// <summary>The quickscenes.</summary>
internal sealed record QuickscenesAnswer(ImmutableArray<AnimazeQuickscene> Quickslots);
