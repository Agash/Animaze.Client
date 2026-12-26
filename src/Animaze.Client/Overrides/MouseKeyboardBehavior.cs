using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The avatar uses a mouse and a keyboard of its own.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="KeyboardScale">The size of the keyboard. Null keeps the value as it is.</param>
/// <param name="HandToKeyboardDistance">The distance from the hands to the keyboard. Null keeps the value as it is.</param>
/// <param name="XAxisOffset">How far the keyboard is moved along X. Null keeps the value as it is.</param>
/// <param name="YAxisOffset">How far the keyboard is moved along Y. Null keeps the value as it is.</param>
/// <param name="ZAxisOffset">How far the keyboard is moved along Z. Null keeps the value as it is.</param>
/// <remarks>The API names the last offset with a space at its end.</remarks>
public sealed record MouseKeyboardBehavior(
    bool IsEnabled,
    [property: JsonPropertyName("keyboardScale")] float? KeyboardScale = null,
    [property: JsonPropertyName("handToKeyboardDist")] float? HandToKeyboardDistance = null,
    float? XAxisOffset = null,
    float? YAxisOffset = null,
    [property: JsonPropertyName("zAxisOffset ")] float? ZAxisOffset = null
) : AnimazeOverride(BehaviorName, IsEnabled), IAnimazeOverride<MouseKeyboardBehavior>
{
    private const string BehaviorName = "Mouse Keyboard Behavior";

    static string IAnimazeOverride<MouseKeyboardBehavior>.Name => BehaviorName;

    static JsonTypeInfo<MouseKeyboardBehavior> IAnimazeOverride<MouseKeyboardBehavior>.Json =>
        OverridesJsonContext.Default.MouseKeyboardBehavior;
}
