namespace Animaze.Client;

/// <summary>Another avatar was loaded.</summary>
/// <param name="avatarName">The name of the avatar loaded now.</param>
public sealed class AvatarChangedEventArgs(string avatarName) : EventArgs
{
    /// <summary>Gets the name of the avatar loaded now.</summary>
    public string AvatarName { get; } = avatarName;
}
