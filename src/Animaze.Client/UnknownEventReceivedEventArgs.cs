using System.Text.Json;

namespace Animaze.Client;

/// <summary>Animaze sent an event this library does not know.</summary>
/// <param name="name">The event's name.</param>
/// <param name="message">The whole message.</param>
public sealed class UnknownEventReceivedEventArgs(string name, JsonElement message) : EventArgs
{
    /// <summary>Gets the event's name.</summary>
    public string Name { get; } = name;

    /// <summary>Gets the whole message, as Animaze sent it.</summary>
    public JsonElement Message { get; } = message;
}
