using System.Collections.Immutable;

namespace Animaze.Client.Internal;

/// <summary>The emotes.</summary>
internal sealed record EmotesAnswer(ImmutableArray<AnimazeEmote> Emotes);
