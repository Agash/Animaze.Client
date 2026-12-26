namespace Animaze.Client;

/// <summary>Where Animaze listens, and how long to wait for it.</summary>
public sealed class AnimazeClientOptions
{
    /// <summary>Gets or sets the address of the API. The port is in Animaze's settings, under Animaze API.</summary>
    public Uri Endpoint { get; set; } = new("ws://localhost:9000");

    /// <summary>
    /// Gets or sets how long a request waits for its answer. Loading an avatar and a reply of ChatPal take Animaze a while.
    /// </summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Gets or sets the clock the timeouts run on.</summary>
    public TimeProvider TimeProvider { get; set; } = TimeProvider.System;
}
