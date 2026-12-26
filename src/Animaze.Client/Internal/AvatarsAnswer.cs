using System.Collections.Immutable;

namespace Animaze.Client.Internal;

/// <summary>The avatars that can be loaded.</summary>
internal sealed record AvatarsAnswer(ImmutableArray<string> Avatars);
