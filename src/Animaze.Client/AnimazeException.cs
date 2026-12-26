namespace Animaze.Client;

/// <summary>Animaze refused a request, did not answer it, or could not be reached.</summary>
public sealed class AnimazeException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="AnimazeException"/> class.</summary>
    public AnimazeException() { }

    /// <summary>Initializes a new instance of the <see cref="AnimazeException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    public AnimazeException(string message)
        : base(message) { }

    /// <summary>Initializes a new instance of the <see cref="AnimazeException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    /// <param name="innerException">The cause.</param>
    public AnimazeException(string message, Exception innerException)
        : base(message, innerException) { }

    /// <summary>Gets the action Animaze refused or answered in an unknown form, or null when no answer came.</summary>
    public string? Action { get; init; }
}
