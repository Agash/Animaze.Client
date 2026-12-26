using System.Text.Json.Serialization.Metadata;
using Animaze.Client.Internal;

namespace Animaze.Client.Overrides;

/// <summary>The avatar blinks by itself.</summary>
/// <param name="IsEnabled">Whether the override is on.</param>
/// <param name="Frequency">How often it blinks. Null keeps the value as it is.</param>
public sealed record AutoBlink(bool IsEnabled, float? Frequency = null)
    : AnimazeOverride(BehaviorName, IsEnabled),
        IAnimazeOverride<AutoBlink>
{
    private const string BehaviorName = "Auto Blink";

    static string IAnimazeOverride<AutoBlink>.Name => BehaviorName;

    static JsonTypeInfo<AutoBlink> IAnimazeOverride<AutoBlink>.Json =>
        OverridesJsonContext.Default.AutoBlink;
}
