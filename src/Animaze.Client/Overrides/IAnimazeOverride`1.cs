using System.Text.Json.Serialization.Metadata;

namespace Animaze.Client.Overrides;

/// <summary>Lets the client ask for an override by its type.</summary>
/// <typeparam name="TSelf">The override.</typeparam>
public interface IAnimazeOverride<TSelf>
    where TSelf : AnimazeOverride, IAnimazeOverride<TSelf>
{
    /// <summary>Gets the name Animaze gives it.</summary>
    internal static abstract string Name { get; }

    /// <summary>Gets how it is written and read.</summary>
    internal static abstract JsonTypeInfo<TSelf> Json { get; }

    /// <summary>Puts right what Animaze answers wrongly.</summary>
    internal static virtual TSelf Correct(TSelf answer) => answer;
}
