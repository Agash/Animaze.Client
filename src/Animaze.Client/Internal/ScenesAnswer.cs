using System.Collections.Immutable;

namespace Animaze.Client.Internal;

/// <summary>The scenes that can be loaded.</summary>
internal sealed record ScenesAnswer(ImmutableArray<string> Scenes);
