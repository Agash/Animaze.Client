using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The mouth opens with the voice.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="MouthSmoothTime">How smoothly it moves. Null keeps the value as it is.</param>
/// <param name="SoundSensitivity">How strongly it reacts to the voice. Null keeps the value as it is.</param>
public sealed record SoundToMouthOpen(
    bool IsEnabled,
    [property: JsonPropertyName("mouthSmoothTme")] float? MouthSmoothTime = null,
    float? SoundSensitivity = null
) : AnimazeOverride(BehaviorName, IsEnabled), IAnimazeOverride<SoundToMouthOpen>
{
    private const string BehaviorName = "Sound to Mouth Open";

    static string IAnimazeOverride<SoundToMouthOpen>.Name => BehaviorName;

    static JsonTypeInfo<SoundToMouthOpen> IAnimazeOverride<SoundToMouthOpen>.Json =>
        OverridesJsonContext.Default.SoundToMouthOpen;
}
