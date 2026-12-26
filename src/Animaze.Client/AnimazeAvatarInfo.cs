using System.Collections.Immutable;

namespace Animaze.Client;

/// <summary>A loaded avatar.</summary>
/// <param name="ItemName">The name <see cref="AnimazeClient.LoadAvatarAsync"/> takes.</param>
/// <param name="FriendlyName">The name to show.</param>
/// <param name="Description">What Animaze says about it.</param>
/// <param name="ItemType">The kind of avatar, such as <c>Avatar3D</c>.</param>
/// <param name="AnimStandard">The animation standard it follows, such as <c>AnimazeStandard_1_0</c>.</param>
/// <param name="IsCustomized">Whether the user changed it.</param>
/// <param name="Props">The item names of the props it wears.</param>
public sealed record AnimazeAvatarInfo(
    string ItemName,
    string FriendlyName,
    string? Description = null,
    string? ItemType = null,
    string? AnimStandard = null,
    bool IsCustomized = false,
    ImmutableArray<string>? Props = null
);
