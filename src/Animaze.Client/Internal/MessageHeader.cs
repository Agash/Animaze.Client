using System.Text.Json.Serialization;

namespace Animaze.Client.Internal;

/// <summary>What tells the messages apart: an answer has the id of its request, an event has a name.</summary>
internal sealed record MessageHeader(
    string? Id = null,
    string? Error = null,
    string? Event = null,
    [property: JsonPropertyName("new_avatar")] string? NewAvatar = null
);
